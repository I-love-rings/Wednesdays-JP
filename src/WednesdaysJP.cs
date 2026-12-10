// Wednesdays 日本語化プラグイン（BepInEx 5）
//
// - 言語「ポルトガル語」（SaveData.language = 4、訳文の列 5）を日本語に置き換えます。
//   訳文は translation_ja.tsv（キー<TAB>訳文）から読みます。訳の無いキーは英語を出します。
// - 言語選択画面のポルトガル国旗を日本の国旗（Japan.png）に、表示名「Português」を「日本語」にします。
// - 日本語のときは、設定の Font を［まきばフォント／Zen Maru Gothic］、Retro Font を［LINE Seed JP／Zen Maru Gothic］にします。
//   ほかの言語から日本語に切り替えたときは、まきばフォントと LINE Seed JP を選び直します。
// - 日本語の行頭・行末禁則のため、TextMeshPro の禁則文字表に文字を足します。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Wednesday.Localization;

[BepInPlugin("jp.ilovering.wednesdaysjp", "Wednesdays Japanese", WednesdaysJP.VERSION)]
public class WednesdaysJP : BaseUnityPlugin
{
    public const string VERSION = "1.0.0";
    const int JA_LANGUAGE = 4;          // SaveData.language（元はポルトガル語）
    const int JA_COLUMN = JA_LANGUAGE + 1; // Localization_Bank の列（0 は話し手）

    static BepInEx.Logging.ManualLogSource log;
    static string dir;
    static readonly Dictionary<string, string> ja = new Dictionary<string, string>();

    static ConfigEntry<int> cfgPointSize, cfgPadding, cfgAtlas;
    static ConfigEntry<float> cfgDurationFactor;

    static TMP_FontAsset fMakiba, fZen, fSeed;
    static TMP_FontAsset[] origFonts, origParc, jpFonts, jpParc;
    static TMP_FontAsset origTitle;
    static readonly HashSet<TMP_FontAsset> ours = new HashSet<TMP_FontAsset>();
    static readonly Dictionary<int, TMP_FontAsset> remapped = new Dictionary<int, TMP_FontAsset>();
    static int applied = -1; // -1: まだ, 0: 日本語以外, 1: 日本語
    static Sprite flag;
    static bool fontsFailed;

    void Awake()
    {
        log = Logger;
        dir = Path.GetDirectoryName(Info.Location);
        cfgPointSize = Config.Bind("Font", "SamplingPointSize", 64, "日本語フォントのアトラスに描く文字の大きさ（px）");
        cfgPadding = Config.Bind("Font", "AtlasPadding", 7, "アトラスの文字の余白（px）");
        cfgAtlas = Config.Bind("Font", "AtlasSize", 2048, "アトラスの一辺（px）。足りなくなると自動で枚数が増えます");
        cfgDurationFactor = Config.Bind("Text", "AutoTextDurationFactor", 2.5f,
            "オートモードで台詞を表示しておく時間を、日本語の文字数の何倍で数えるか（英語は 1 文字 = 1）");
        LoadTsv();

        var h = new Harmony("jp.ilovering.wednesdaysjp");
        Patch(h, AccessTools.Method(typeof(Localization_Bank), "Get_Localized_String"), "PreGetLocalized", null);
        Patch(h, AccessTools.Method(typeof(OptionMenu), "ChangeLang"), null, "PostSync");
        Patch(h, AccessTools.Method(typeof(OptionMenu), "ChangeOptionFromOutside"), "PreSync", null);
        // セーブが無いとき、ゲームの Load は途中で例外になる（元のゲームの動作）ので、後置ではなく finalizer で呼ぶ
        try { h.Patch(AccessTools.Method(typeof(OptionMenu), "Load"), finalizer: new HarmonyMethod(typeof(WednesdaysJP), "FinLoad")); }
        catch (Exception e) { log.LogError("パッチ失敗 Load: " + e); }
        Patch(h, AccessTools.Method(typeof(OptionMenu), "RevertToDefaultSettings"), null, "PostSync");
        Patch(h, AccessTools.Method(typeof(OptionMenu), "GetOptionValueText"), null, "PostOptionValueText");
        Patch(h, AccessTools.Method(typeof(VideoManager), "PlayVideo"), "PrePlayVideo", null);
        Patch(h, AccessTools.Method(typeof(GameManager), "GetMessageDuration"), "PreMessageDuration", null);
        Patch(h, AccessTools.PropertySetter(typeof(TMP_Text), "text"), null, "PostSetText");
        Patch(h, AccessTools.PropertySetter(typeof(TMP_Text), "font"), null, "PostSetText");
        Patch(h, AccessTools.PropertySetter(typeof(Image), "sprite"), "PreSetSprite", null);
        SceneManager.sceneLoaded += OnSceneLoaded;
        log.LogInfo("Wednesdays 日本語化 " + VERSION + " 訳文 " + ja.Count + " 件");
    }

    static void Patch(Harmony h, System.Reflection.MethodBase target, string prefix, string postfix)
    {
        if (target == null) { log.LogError("パッチ先が見つかりません: " + (prefix ?? postfix)); return; }
        try
        {
            h.Patch(target,
                prefix == null ? null : new HarmonyMethod(typeof(WednesdaysJP), prefix),
                postfix == null ? null : new HarmonyMethod(typeof(WednesdaysJP), postfix));
        }
        catch (Exception e) { log.LogError("パッチ失敗 " + target.Name + ": " + e); }
    }

    // ---- 訳文 ----
    static void LoadTsv()
    {
        string p = Path.Combine(dir, "translation_ja.tsv");
        if (!File.Exists(p)) { log.LogError("translation_ja.tsv がありません: " + p); return; }
        foreach (var line in File.ReadAllLines(p, Encoding.UTF8))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            int t = line.IndexOf('\t');
            if (t <= 0) continue;
            ja[line.Substring(0, t)] = Unescape(line.Substring(t + 1));
        }
    }

    static string Unescape(string s)
    {
        if (s.IndexOf('\\') < 0) return s;
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\\' && i + 1 < s.Length)
            {
                char n = s[++i];
                if (n == 'n') sb.Append('\n');
                else if (n == 't') sb.Append('\t');
                else if (n == 'r') sb.Append('\r');
                else sb.Append(n);
            }
            else sb.Append(c);
        }
        return sb.ToString();
    }

    static bool IsJa()
    {
        var om = OptionMenu.Instance;
        return om != null && om.gameData != null && om.gameData.language == JA_LANGUAGE;
    }

    static bool PreGetLocalized(string expression, ref int language_index, ref bool found_expression, ref string __result)
    {
        if (expression == "LanguagePortuguese") { __result = "日本語"; found_expression = true; return false; }
        if (language_index == JA_COLUMN)
        {
            string s;
            if (expression != null && ja.TryGetValue(expression, out s)) { __result = s; found_expression = true; return false; }
            language_index = 1; // 訳が無いときは英語
        }
        return true;
    }

    static void PostOptionValueText(ref string __result)
    {
        if (!IsJa() || __result == null) return;
        if (__result == "Stereo") __result = "ステレオ";
        else if (__result == "Mono") __result = "モノラル";
    }

    static void PrePlayVideo(ref VideoManager.E_VideoEntryId id)
    {
        // ポルトガル語版のロゴ動画の代わりに英語版を流す
        if (id == VideoManager.E_VideoEntryId.CNC_PT) id = VideoManager.E_VideoEntryId.CNC_EN;
    }

    static void PreMessageDuration(ref string message)
    {
        // オートモードの表示時間は文字数に比例するので、日本語の文字を多めに数える
        if (message == null || !IsJa()) return;
        int n = 0;
        foreach (char c in message) if (c >= 0x3000) n++;
        int extra = (int)(n * (cfgDurationFactor.Value - 1f));
        if (extra > 0) message = message + new string(' ', extra);
    }

    // ---- 言語とフォント ----
    static void PreSync() { Sync(true); }
    static void PostSync() { Sync(true); }
    static Exception FinLoad(Exception __exception)
    {
        try { Sync(false); } catch (Exception e) { log.LogWarning("読み込み後の処理に失敗: " + e.Message); }
        return __exception; // ゲームの例外はそのまま（動作を変えない）
    }

    static void Sync(bool byUser)
    {
        var om = OptionMenu.Instance;
        if (om == null || om.gameData == null || om.baseSettings == null) return;
        EnsureFonts(om.baseSettings);
        if (fontsFailed) return;
        int state = om.gameData.language == JA_LANGUAGE ? 1 : 0;
        if (state == applied) return;
        bool fromOther = applied == 0;
        applied = state;
        var s = om.baseSettings;
        s.fonts = state == 1 ? jpFonts : origFonts;
        s.parcFonts = state == 1 ? jpParc : origParc;
        s.stillHeroesTitle = state == 1 ? jpFonts[0] : origTitle;
        if (state == 1 && fromOther && byUser)
        {
            // ほかの言語から日本語にしたときは、まきばフォント・LINE Seed JP を選ぶ
            om.gameData.currentFont = 0;
            om.gameData.currentParcFont = 0;
            try { om.Save(); } catch (Exception e) { log.LogWarning("保存できません: " + e.Message); }
        }
        om.gameData.currentFont = Mathf.Clamp(om.gameData.currentFont, 0, s.fonts.Length - 1);
        om.gameData.currentParcFont = Mathf.Clamp(om.gameData.currentParcFont, 0, s.parcFonts.Length - 1);
        RemapAll();
        log.LogInfo(state == 1 ? "日本語に切り替え" : "日本語以外に切り替え");
    }

    static void EnsureFonts(SettingsData s)
    {
        if (fMakiba != null || fontsFailed) return;
        try
        {
            origFonts = s.fonts; origParc = s.parcFonts; origTitle = s.stillHeroesTitle;
            Material baseMat = null;
            foreach (var f in origFonts) if (f != null && f.name.IndexOf("Luciole", StringComparison.OrdinalIgnoreCase) >= 0) baseMat = f.material;
            if (baseMat == null && origFonts.Length > 0 && origFonts[0] != null) baseMat = origFonts[0].material;
            fZen = MakeFont("ZenMaruGothic-Medium.ttf", "Zen Maru Gothic", baseMat);
            fMakiba = MakeFont("MakibaFont13.ttf", "まきばフォント", baseMat);
            fSeed = MakeFont("LINESeedJP-Regular.ttf", "LINE Seed JP", baseMat);
            if (fZen == null || fMakiba == null || fSeed == null) { fontsFailed = true; fMakiba = null; return; }
            // まきばフォントに無い漢字などは Zen Maru Gothic で出す
            fMakiba.fallbackFontAssetTable = new List<TMP_FontAsset> { fZen };
            fSeed.fallbackFontAssetTable = new List<TMP_FontAsset> { fZen };
            jpFonts = new TMP_FontAsset[Math.Max(2, origFonts.Length)];
            jpParc = new TMP_FontAsset[Math.Max(2, origParc.Length)];
            for (int i = 0; i < jpFonts.Length; i++) jpFonts[i] = i == 0 ? fMakiba : fZen;
            for (int i = 0; i < jpParc.Length; i++) jpParc[i] = i == 0 ? fSeed : fZen;
            // ゲームのフォントにも日本語の代替フォントを付ける（言語名「日本語」など、日本語以外の設定でも出る文字のため）
            foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (f == null || ours.Contains(f)) continue;
                if (f.fallbackFontAssetTable == null) f.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!f.fallbackFontAssetTable.Contains(fMakiba)) f.fallbackFontAssetTable.Add(fMakiba);
            }
            AddLineBreakingRules();
            log.LogInfo("日本語フォントを作成しました");
            if (Environment.GetEnvironmentVariable("WJP_SELFTEST") == "1") SelfTest();
        }
        catch (Exception e)
        {
            fontsFailed = true; fMakiba = null;
            log.LogError("日本語フォントを作れません: " + e);
        }
    }

    // 開発用: 環境変数 WJP_SELFTEST=1 のとき、文字をアトラスに描いて PNG に書き出す
    static void SelfTest()
    {
        string test = "日本語のテスト、まきばフォント。「鬱」憂鬱！？……ABCabc123";
        foreach (var fa in new[] { fMakiba, fZen, fSeed })
        {
            string missing;
            bool ok = fa.TryAddCharacters(test, out missing, false);
            log.LogInfo("SelfTest " + fa.name + " ok=" + ok + " missing=[" + missing + "] atlases=" + fa.atlasTextures.Length
                + " shader=" + (fa.material != null && fa.material.shader != null ? fa.material.shader.name : "null"));
            try
            {
                var png = ImageConversion.EncodeToPNG(fa.atlasTexture);
                File.WriteAllBytes(Path.Combine(dir, "selftest_" + fa.atlasTexture.GetInstanceID() + ".png"), png);
            }
            catch (Exception e) { log.LogWarning("SelfTest png: " + e.Message); }
        }
        string v; ja.TryGetValue("LangKey", out v);
        log.LogInfo("SelfTest LangKey=" + v + " kinsoku=" + TMP_Settings.linebreakingRules.followingCharacters.Contains('…'));
    }

    static TMP_FontAsset MakeFont(string file, string displayName, Material baseMat)
    {
        string p = Path.Combine(dir, file);
        if (!File.Exists(p)) { log.LogError("フォントがありません: " + p); return null; }
        int pad = cfgPadding.Value, size = cfgAtlas.Value;
        var fa = TMP_FontAsset.CreateFontAsset(p, 0, cfgPointSize.Value, pad, GlyphRenderMode.SDFAA, size, size);
        if (fa == null) { log.LogError("フォントを読めません: " + p); return null; }
        fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fa.isMultiAtlasTexturesEnabled = true;
        fa.name = displayName;
        fa.hideFlags = HideFlags.DontUnloadUnusedAsset;
        if (baseMat != null)
        {
            // ゲームのフォント（Luciole）と同じシェーダー・設定のマテリアルにする
            var m = new Material(baseMat);
            m.name = displayName + " Material";
            m.SetTexture(ShaderUtilities.ID_MainTex, fa.atlasTexture);
            m.SetFloat(ShaderUtilities.ID_TextureWidth, size);
            m.SetFloat(ShaderUtilities.ID_TextureHeight, size);
            m.SetFloat(ShaderUtilities.ID_GradientScale, pad + 1);
            m.SetFloat(ShaderUtilities.ID_WeightNormal, fa.normalStyle);
            m.SetFloat(ShaderUtilities.ID_WeightBold, fa.boldStyle);
            try { ShaderUtilities.UpdateShaderRatios(m); } catch { }
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            fa.material = m;
        }
        if (fa.material != null) fa.material.hideFlags = HideFlags.DontUnloadUnusedAsset;
        if (fa.atlasTexture != null) fa.atlasTexture.hideFlags = HideFlags.DontUnloadUnusedAsset;
        ours.Add(fa);
        return fa;
    }

    static void AddLineBreakingRules()
    {
        var r = TMP_Settings.linebreakingRules;
        if (r == null) { TMP_Settings.LoadLinebreakingRules(); r = TMP_Settings.linebreakingRules; }
        if (r == null || r.leadingCharacters == null || r.followingCharacters == null) { log.LogWarning("禁則文字表がありません"); return; }
        // 行頭に来てはいけない文字
        foreach (char c in "、。，．・：；？！ー－—―…‥〜～）」』】〕〉》｝］’”ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶㇰㇱㇲㇳㇴㇵㇶㇷㇸㇹㇺㇻㇼㇽㇾㇿ々〻ゝゞヽヾ!?,.:;)]}%％")
            r.followingCharacters.Add(c);
        // 行末に来てはいけない文字
        foreach (char c in "「『（【〔〈《｛［‘“([{")
            r.leadingCharacters.Add(c);
    }

    // ---- ゲームの仕組みの外で文字を出す表示（フォント固定のラベル）----
    static bool HasJa(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        foreach (char c in s) if (c >= 0x3000 && c < 0xFF00) return true;
        return false;
    }

    static TMP_FontAsset JpFor(TMP_FontAsset f)
    {
        var om = OptionMenu.Instance;
        int cf = om != null && om.gameData != null ? om.gameData.currentFont : 0;
        int cp = om != null && om.gameData != null ? om.gameData.currentParcFont : 0;
        bool parc = false;
        if (origParc != null && f != null)
        {
            bool inFonts = Array.IndexOf(origFonts, f) >= 0;
            if (!inFonts && (Array.IndexOf(origParc, f) >= 0 || f.name.IndexOf("Pixelify", StringComparison.OrdinalIgnoreCase) >= 0)) parc = true;
        }
        return parc ? jpParc[Mathf.Clamp(cp, 0, jpParc.Length - 1)] : jpFonts[Mathf.Clamp(cf, 0, jpFonts.Length - 1)];
    }

    static void RemapFont(TMP_Text t)
    {
        if (t == null || fMakiba == null) return;
        var f = t.font;
        if (f == null) return;
        int id = t.GetInstanceID();
        bool ja = HasJa(t.text);
        if (ja && !ours.Contains(f))
        {
            // 日本語の文字を含む表示は、言語の設定にかかわらず日本語フォントで出す
            // （言語選択画面の「日本語」は、日本語を選ぶ前から表示されるため）
            remapped[id] = f; // ゲームがあとから設定したフォントを、戻すときのために覚えておく
            t.font = JpFor(f);
        }
        else if (!ja && ours.Contains(f) && applied != 1)
        {
            TMP_FontAsset o;
            if (remapped.TryGetValue(id, out o)) { remapped.Remove(id); t.font = o; }
        }
    }

    static bool inSetText;
    static void PostSetText(TMP_Text __instance)
    {
        if (inSetText || applied < 0) return;
        inSetText = true;
        try { RemapFont(__instance); } catch { }
        finally { inSetText = false; }
    }

    static void RemapAll()
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (t == null || !t.gameObject.scene.IsValid()) continue;
            try { RemapFont(t); } catch { }
        }
    }

    // ---- 国旗 ----
    static Sprite Flag()
    {
        if (flag != null) return flag;
        string p = Path.Combine(dir, "Japan.png");
        if (!File.Exists(p)) return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(tex, File.ReadAllBytes(p));
        tex.name = "Japan";
        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        flag = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        flag.name = "Japan";
        flag.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return flag;
    }

    static void PreSetSprite(ref Sprite value)
    {
        if (value != null && value.name == "Portugal") { var f = Flag(); if (f != null) value = f; }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            var f = Flag();
            if (f != null)
                foreach (var img in Resources.FindObjectsOfTypeAll<Image>())
                    if (img != null && img.sprite != null && img.sprite.name == "Portugal") img.sprite = f;
            if (applied >= 0) RemapAll();
        }
        catch (Exception e) { log.LogWarning("シーン読み込み時の処理に失敗: " + e.Message); }
    }
}
