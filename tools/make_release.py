#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""配布用 zip（Wednesdays_JP_Patch_v<版>.zip）を作ります。

  py -3 tools\make_release.py                 … zip を作る
  py -3 tools\make_release.py --install [ゲームフォルダ]
                                              … zip を作り、同じ中身をゲームに入れる（インストーラーを使う）

zip の中身: インストール.bat / アンインストール.bat / WednesdaysJP_install.ps1 / README.txt / files\（ゲームフォルダに入れるもの）
検査: bat が CRLF か、訳文 TSV に英語の原文が入っていないか（キーと訳文だけか）
"""
import json, os, re, subprocess, sys, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
DIST = os.path.join(ROOT, "配布用")
SRC_CS = os.path.join(ROOT, "src", "WednesdaysJP.cs")
DEFAULT_GAME = r"C:\Program Files (x86)\Steam\steamapps\common\Wednesdays"


def version():
    m = re.search(r'VERSION\s*=\s*"([^"]+)"', open(SRC_CS, encoding="utf-8").read())
    return m.group(1)


def check():
    ok = True
    for b in ("インストール.bat", "アンインストール.bat"):
        data = open(os.path.join(DIST, b), "rb").read()
        if data.count(b"\n") != data.count(b"\r\n"):
            print("CRLF ではありません:", b); ok = False
    tsv = os.path.join(DIST, "files", "BepInEx", "plugins", "WednesdaysJP", "translation_ja.tsv")
    src = json.load(open(os.path.join(ROOT, "work", "tr", "source_all.json"), encoding="utf-8"))
    en_long = {e["en"] for e in src if len(e["en"]) >= 25}
    n = 0
    for line in open(tsv, encoding="utf-8"):
        if line.startswith("#"):
            continue
        parts = line.rstrip("\n").split("\t")
        if len(parts) != 2:
            print("TSV の形が違います:", line[:60]); ok = False; continue
        # クレジットの人名だけの行は原文と同じでよい
        if not parts[0].startswith("Credits") and parts[1].replace("\\n", "\n") in en_long:
            n += 1
    if n:
        print("英語の原文と同じ訳文が %d 件あります（未訳の疑い）" % n); ok = False
    return ok


def main():
    v = version()
    if not check():
        print("検査で問題がありました。zip は作りません。"); sys.exit(1)
    out = os.path.join(ROOT, "Wednesdays_JP_Patch_v%s.zip" % v)
    readme = open(os.path.join(DIST, "README.txt"), encoding="utf-8").read().replace("{VERSION}", v)
    readme = readme.replace("\r\n", "\n").replace("\n", "\r\n")
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        for name in ("インストール.bat", "アンインストール.bat", "WednesdaysJP_install.ps1"):
            z.write(os.path.join(DIST, name), name)
        z.writestr("README.txt", readme.encode("utf-8-sig"))
        files = os.path.join(DIST, "files")
        for d, _, fs in os.walk(files):
            for f in sorted(fs):
                p = os.path.join(d, f)
                if f.startswith("selftest_"):
                    continue
                z.write(p, os.path.relpath(p, DIST))
    print("作成:", out, os.path.getsize(out), "bytes")
    if "--install" in sys.argv:
        i = sys.argv.index("--install")
        game = sys.argv[i + 1] if len(sys.argv) > i + 1 else DEFAULT_GAME
        tmp = os.path.join(ROOT, "work", "release_test")
        if os.path.isdir(tmp):
            import shutil; shutil.rmtree(tmp)
        with zipfile.ZipFile(out) as z:
            z.extractall(tmp)
        r = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
                            os.path.join(tmp, "WednesdaysJP_install.ps1"), "-Game", game])
        sys.exit(r.returncode)


if __name__ == "__main__":
    main()
