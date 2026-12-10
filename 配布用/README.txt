Wednesdays 日本語化パッチ（非公式） v{VERSION}
================================================

■ 対応
PC 版「Wednesdays」（Steam 版）

■ これは何か
「Wednesdays」を日本語で遊べるようにするパッチです。
・ゲームの会話・メニュー・パークの文章をすべて日本語にします（有志による翻訳）
・言語の一覧の「Português」（ポルトガル語）の位置を「日本語」に置き換えます
  （最初の言語選択画面では、ポルトガルの国旗の位置に日本の国旗が出ます）
・日本語の表示には次のフォントを使います
    フォント（Font。会話・メニュー）          : まきばフォント（既定）／ Zen Maru Gothic
    レトロフォント（Retro Font。パークなど）  : LINE Seed JP（既定）／ Zen Maru Gothic
・日本語の禁則処理（行頭に「、。」）ー」などが来ない、行末に「「（」が残らない）を入れています
ゲーム本体のファイルは書き換えません。ポルトガル語では遊べなくなります（アンインストールで戻ります）。

■ ご注意（作品の内容）
この作品は、子ども時代の性暴力（近親姦を含む）とその後の人生を扱っています。
ゲーム内の注意書き（Content Warning）も日本語で読めます。

■ インストール
1. zip をすべて展開します（中のファイルをばらばらにしないでください）。
2. ゲームを終了した状態で「インストール.bat」をダブルクリックします。
   ゲームフォルダは Steam のライブラリ情報から自動で探します。
   見つからないときは、Wednesdays.exe があるフォルダを入力してください。
3. ゲームを起動し、最初の言語選択（SELECT LANGUAGE）で日本の国旗の「日本語」を選びます。
   言語選択がもう出ない場合は、タイトル画面の SETTiNGS → GENERAL → LANGUAGE で「日本語」にします。
   （日本語にすると、それぞれ「設定」→「全般」→「言語」と表示されます）

上書きする同じ名前のファイル（他の MOD の winhttp.dll など）は、
ゲームフォルダ\WednesdaysJP_backup に退避してから入れます。

■ フォントの切り替え
タイトル画面の「設定」→「テキスト」で切り替えます（英語表示では SETTiNGS → TEXT）。
・フォント（Font）             : まきばフォント ⇔ Zen Maru Gothic
・レトロフォント（Retro Font） : LINE Seed JP ⇔ Zen Maru Gothic
ほかの言語から日本語に切り替えたときは、まきばフォントと LINE Seed JP に戻ります。
まきばフォントに無い漢字は、Zen Maru Gothic の字形で表示されます。

■ アンインストール（元に戻す）
ゲームを終了した状態で「アンインストール.bat」をダブルクリックします。
パッチのファイルを取り除き、WednesdaysJP_backup に退避したファイルを元に戻します。
日本語にしていた場合は、次の起動でポルトガル語になるので、言語を選び直してください。

手で戻す場合は、ゲームフォルダから次のものを削除してください。
・winhttp.dll
・doorstop_config.ini
・.doorstop_version
・BepInEx フォルダ（他の BepInEx の MOD を使っている場合は BepInEx\plugins\WednesdaysJP だけ）
・Wednesdays日本語化パッチ_README.txt
WednesdaysJP_backup フォルダがあれば、その中身をゲームフォルダに戻してください。

■ 入っているもの
・BepInEx 5.4.23.6（MOD を読み込む仕組み。winhttp.dll・doorstop_config.ini・.doorstop_version・BepInEx フォルダ）
・BepInEx\plugins\WednesdaysJP\WednesdaysJP.dll（このパッチ本体）
・BepInEx\plugins\WednesdaysJP\translation_ja.tsv（日本語の訳文。キーと訳文だけで、原文は含みません）
・BepInEx\plugins\WednesdaysJP\Japan.png（言語選択画面の日本の国旗。このパッチ用に描いたもの）
・BepInEx\plugins\WednesdaysJP\MakibaFont13.ttf（まきばフォント v1.3）
・BepInEx\plugins\WednesdaysJP\ZenMaruGothic-Medium.ttf（Zen Maru Gothic Medium）
・BepInEx\plugins\WednesdaysJP\LINESeedJP-Regular.ttf（LINE Seed JP Regular）
フォントファイルは配布元のものを、手を加えずに同梱しています。

■ 設定
BepInEx\config\jp.ilovering.wednesdaysjp.cfg（初回起動で作られます）
・[Text] AutoTextDurationFactor … オートモードで台詞を表示しておく時間の長さ（日本語 1 文字を英語の何文字として数えるか）
・[Font] … 日本語フォントの文字を描く大きさなど（ふつうは変えなくてかまいません）

■ ライセンス
・パッチのプログラム: MIT License
・訳文: 有志による非公式の翻訳です
・まきばフォント: (C)hui 2005（作者: ふい氏「ふい字置き場」）
    配布元: https://www.vector.co.jp/download/file/data/writing/fh458558.html
    フリーウェア。作者の利用規約により、ゲームなどへの同梱は事前連絡なしで可。フォントファイルの販売・加工は不可。
    同梱の説明書: BepInEx\plugins\WednesdaysJP\MakibaFont_Readme.txt
・Zen Maru Gothic: Copyright 2021 The Zen Maru Gothic Project Authors
    SIL Open Font License 1.1（BepInEx\plugins\WednesdaysJP\ZenMaruGothic_OFL.txt）
・LINE Seed JP: © LY Corporation
    SIL Open Font License 1.1（BepInEx\plugins\WednesdaysJP\LINESeedJP_OFL.txt）
・BepInEx 5: MIT License（BepInEx\BepInEx_LICENSE.txt）
    同梱の UnityDoorstop（winhttp.dll）: GNU LGPL 2.1（BepInEx\UnityDoorstop_LICENSE.txt）

■ 注意
非公式のパッチです。ゲームの権利者（The Pixel Hunt）とは関係ありません。利用は自己責任でお願いします。
ゲームの更新でパッチが効かなくなることがあります。その場合は、いったんアンインストールしてください。
