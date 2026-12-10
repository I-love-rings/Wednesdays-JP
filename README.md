# Wednesdays 日本語化パッチ（非公式）

PC 版「Wednesdays」（Steam 版）を日本語で遊べるようにする非公式パッチと、その翻訳・ビルド用のツールです。
言語の一覧の「Português」を「日本語」に置き換え、会話・メニュー・パークの文章（6,250 項目）を日本語で表示します。

- 配布物: [Releases](https://github.com/I-love-rings/Wednesdays-JP/releases) の `Wednesdays_JP_Patch_v*.zip`
- 利用者向けの説明: [配布用/README.txt](配布用/README.txt)（配布 zip の README.txt）

## 使い方（要約）

1. zip を好きな場所にすべて展開する
2. ゲームを終了した状態で `インストール.bat` を実行する（ゲームフォルダは Steam のライブラリから自動で探す）
3. 最初の言語選択（SELECT LANGUAGE）で日の丸の「日本語」を選ぶ。言語選択が出ないときは SETTiNGS → GENERAL → LANGUAGE で「日本語」にする

元に戻すときは `アンインストール.bat`。

この作品は、子ども時代の性暴力（近親姦を含む）とその後の人生を扱っています。ゲーム内の注意書き（Content Warning）も日本語で読めます。

## しくみ

| 項目 | 内容 |
|---|---|
| ゲーム | Unity 6000.0.59f2 / x64 / Mono / TextMeshPro。会話は ink |
| 文章 | すべて `Resources/Localized_Data`（`Localization_Bank`）にあり、列は SPEAKER・英・仏・独・西・葡・Comments。原語はフランス語。会話の ink は `話し手@ キー` の形で、表示時にキーで引く |
| 方式 | BepInEx 5.4.23.6（x64）＋ Harmony のプラグイン `WednesdaysJP.dll`（[src/WednesdaysJP.cs](src/WednesdaysJP.cs)）。ゲームのファイルは書き換えない |
| 言語 | ポルトガル語（`SaveData.language` = 4）の枠を日本語にする。訳文は `translation_ja.tsv`（キー<TAB>訳文）から引き、訳の無いキーは英語。言語名「日本語」は全言語で表示 |
| 国旗 | 言語選択画面の `Portugal` のスプライトを、このパッチ用に描いた日の丸（[src/make_flag.py](src/make_flag.py)）に差し替え |
| フォント | 日本語のとき、設定の Font を［まきばフォント, Zen Maru Gothic］、Retro Font を［LINE Seed JP, Zen Maru Gothic］にする。TTF から実行時に `TMP_FontAsset.CreateFontAsset` で動的フォントを作り、マテリアルはゲームの Luciole のものを複製。まきばフォントに無い字は Zen Maru Gothic で出す。日本語以外の設定でも、日本語の字を含む表示（言語名など）は日本語フォントで出す |
| 禁則 | TextMeshPro の行頭・行末禁則表に「、。」）ー…ゃ」などと「「（」などを追加 |
| そのほか | オートモードの表示時間（文字数比例）は日本語 1 字を 2.5 字として数える。ポルトガル語版のロゴ動画は英語版に差し替え。「Stereo」「Mono」を日本語に |
| 配布 | BepInEx・プラグイン・訳文の TSV・フォント・インストーラ（PowerShell）。ゲームのデータや英語・仏語の原文は含めない。インストーラは上書きするファイルを `WednesdaysJP_backup` に退避する |

## フォルダ構成

```
src/
  WednesdaysJP.cs        BepInEx プラグイン
  build_plugin.py        プラグインのビルド（.NET Framework 4 の csc）
  make_flag.py           言語選択画面の日の丸（Japan.png）を描く
tools/
  merge_tr.py            訳文の検査（タグ・記号・文末・フォントに無い字）と TSV の書き出し
  make_release.py        配布 zip を作る（--install でゲームにも入れる）
translation/translation_ja.json  訳文（キー → 日本語。原文は含まない）
配布用/                  配布 zip の中身（インストール.bat・アンインストール.bat・WednesdaysJP_install.ps1・README.txt）
                         files/（BepInEx・プラグイン・フォント）はリポジトリに含めない
fonts/                   フォントのライセンス・説明（フォントファイルは含めない）
work/                    作業用（原文・IL ダンプなどを含むので公開しない）
```

## ビルド手順

Python 3 と .NET Framework 4 の `csc.exe` を使います。リポジトリに含めていないものを用意してください。

- `配布用/files/` に BepInEx 5.4.23.6（win_x64）の中身（`winhttp.dll`・`doorstop_config.ini`・`.doorstop_version`・`BepInEx/core/`）
- `fonts/` と `配布用/files/BepInEx/plugins/WednesdaysJP/` にフォントファイル（下記の入手元から）

```
py -3 tools/merge_tr.py          # 訳文の検査と translation_ja.tsv の書き出し
py -3 src/build_plugin.py        # WednesdaysJP.dll を作る
py -3 tools/make_release.py      # 配布 zip を作る（--install でゲームにも入れる）
```

翻訳は Claude で行い、仏語を正として、人物ごとの一人称・口調、用語、表記揺れを確認しています。

## ライセンス

- プログラムと訳文: MIT License（[LICENSE](LICENSE)）
- まきばフォント v1.3: (C)hui 2005（ふい字置き場。配布元: https://www.vector.co.jp/download/file/data/writing/fh458558.html ）。ゲームなどへの同梱は事前連絡なしで可、フォントファイルの販売・加工は不可（[fonts/Readme_M.txt](fonts/Readme_M.txt)、Shift_JIS）
- Zen Maru Gothic: SIL Open Font License 1.1（https://github.com/googlefonts/zen-marugothic 、[fonts/ZenMaruGothic_OFL.txt](fonts/ZenMaruGothic_OFL.txt)）
- LINE Seed JP: © LY Corporation、SIL Open Font License 1.1（https://github.com/line/seed 、[fonts/LINESeedJP_OFL.txt](fonts/LINESeedJP_OFL.txt)）
- BepInEx: MIT License。同梱の UnityDoorstop（winhttp.dll）は GNU LGPL 2.1

非公式のパッチです。ゲームの権利者（The Pixel Hunt・ARTE France）とは関係ありません。
