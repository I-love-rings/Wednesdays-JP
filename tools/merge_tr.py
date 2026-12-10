#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""翻訳の出力（work\tr\out\*.json）をまとめて検査し、translation\translation_ja.json と
配布用\BepInEx\plugins\WednesdaysJP\translation_ja.tsv を作ります。

  py -3 tools\merge_tr.py            … まとめて検査・書き出し
  py -3 tools\merge_tr.py --check    … 検査だけ（書き出さない）

検査と自動の整え:
  - 全キーがそろっているか、原文のタグ（<br> <b> {0} [PLAYER] #mood_3 など）が残っているか
  - 記号: ... → ……、半角 !? → 全角、?! → ！？、日本語の間の半角スペースを削る
  - 文末の「。」を削る（ゲームの吹き出しに合わせる）
  - まきばフォントに無い文字（Zen Maru Gothic で代わりに出る）を数える
修正したいときは work\tr\fix_ja.json（{"キー": "訳文"}）に書くと、最優先で使います。
"""
import glob, json, os, re, sys
from collections import Counter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
TR = os.path.join(ROOT, "work", "tr")
OUT_JSON = os.path.join(ROOT, "translation", "translation_ja.json")
OUT_TSV = os.path.join(ROOT, "配布用", "files", "BepInEx", "plugins", "WednesdaysJP", "translation_ja.tsv")
REPORT = os.path.join(HERE, "check_report.txt")
MAKIBA = os.path.join(ROOT, "fonts", "MakibaFont13.ttf")

TAG_RE = re.compile(r"<[^>]+>|\{\d+\}|#\w+")
JA = r"\u3000-\u30ff\u3400-\u9fff\uff00-\uffef"


def normalize(s):
    # 末尾の ink タグ（#mood_3 など）を分けて、本文だけ整える
    m = re.search(r"(\s+#\w+)+\s*$", s)
    tail = ""
    if m:
        tail = " " + " ".join(re.findall(r"#\w+", m.group(0)))
        s = s[:m.start()]
    s = s.replace("\u2026", "...")
    s = re.sub(r"\.{2,}", "……", s)
    s = s.replace("・・・", "……")
    s = re.sub(r"[?？][!！]|[!！][?？]", "！？", s)
    s = re.sub(r"(?<=[%s])!" % JA, "！", s)
    s = re.sub(r"(?<=[%s])\?" % JA, "？", s)
    s = re.sub(r"!(?=[%s]|$)" % JA, "！", s)
    s = re.sub(r"\?(?=[%s]|$)" % JA, "？", s)
    # 日本語の間の半角スペース（<br> の前後などは残す）
    s = re.sub(r"(?<=[%s]) +(?=[%s])" % (JA, JA), "", s)
    s = re.sub(r"(?<=[、。！？」』）]) +", "", s)
    # 文の途中の ！？ のあとに文が続くときは全角スペースを 1 つ入れる（全員の訳をそろえる）
    s = re.sub(r"([！？])\u3000*(?=[^！？」』）\u3000\s<…―ー])", "\\1\u3000", s)
    s = s.rstrip()
    # 文末の「。」を削る（」の前も）
    s = re.sub(r"。(?=」?$)", "", s)
    s = re.sub(r"。(?=(<br>)+$)", "", s)
    return s + tail


def main():
    check_only = "--check" in sys.argv
    src = json.load(open(os.path.join(TR, "source_all.json"), encoding="utf-8"))
    en = {e["key"]: e for e in src}
    got = {}
    for fn in sorted(glob.glob(os.path.join(TR, "out", "*.json"))):
        try:
            d = json.load(open(fn, encoding="utf-8"))
        except Exception as e:
            print("読めません:", fn, e); continue
        for k, v in d.items():
            if k in en and isinstance(v, str):
                got[k] = v
    fix_fn = os.path.join(TR, "fix_ja.json")
    if os.path.exists(fix_fn):
        for k, v in json.load(open(fix_fn, encoding="utf-8")).items():
            got[k] = v

    try:
        from fontTools.ttLib import TTFont
        cmap = TTFont(MAKIBA).getBestCmap()
    except Exception:
        cmap = None

    report = []
    missing = [k for k in en if k not in got]
    out = {}
    nofont = Counter()
    for k, e in en.items():
        if k not in got:
            continue
        s = normalize(got[k].strip())
        tags_en = Counter(TAG_RE.findall(e["en"]))
        tags_ja = Counter(TAG_RE.findall(s))
        if tags_en != tags_ja:
            report.append("タグ不一致 %s\n  en: %s\n  ja: %s" % (k, e["en"], s))
        if cmap is not None:
            for c in s:
                if ord(c) > 0x2FFF and ord(c) not in cmap:
                    nofont[c] += 1
        out[k] = s
    report.insert(0, "訳あり %d / %d、未訳 %d" % (len(out), len(en), len(missing)))
    if missing:
        report.append("未訳: " + " ".join(missing[:200]) + (" …" if len(missing) > 200 else ""))
    if nofont:
        report.append("まきばフォントに無い文字（Zen Maru Gothic で表示）%d 種: %s" % (
            len(nofont), "".join(c for c, _ in nofont.most_common())))
    # 英字が多く残っている訳（固有名詞以外の未訳の疑い）
    for k, s in out.items():
        body = TAG_RE.sub("", s)
        if re.search(r"[a-z]{3,}\s+[a-z]{3,}\s+[a-z]{3,}", body):
            report.append("英文が残っている? %s: %s" % (k, s[:80]))
    open(REPORT, "w", encoding="utf-8").write("\n".join(report) + "\n")
    print("\n".join(report[:40]))
    print("レポート:", REPORT)
    if check_only:
        return
    json.dump(out, open(OUT_JSON, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    os.makedirs(os.path.dirname(OUT_TSV), exist_ok=True)
    with open(OUT_TSV, "w", encoding="utf-8", newline="\n") as f:
        f.write("# Wednesdays 日本語訳（キー<TAB>訳文）。\\n は改行\n")
        for k in sorted(out):
            v = out[k].replace("\\", "\\\\").replace("\t", "\\t").replace("\r", "").replace("\n", "\\n")
            f.write(k + "\t" + v + "\n")
    print("書き出し:", OUT_JSON, OUT_TSV)


if __name__ == "__main__":
    main()
