#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""WednesdaysJP.dll をビルドして 配布用\BepInEx\plugins\WednesdaysJP に出力します。
Windows 標準の .NET Framework 付属 csc.exe（C# 5）を使います。ゲームの DLL を参照するので、ゲームが必要です。
  py -3 src\build_plugin.py ["ゲームフォルダ"]
"""
import os, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
GAME = sys.argv[1] if len(sys.argv) > 1 else r"C:\Program Files (x86)\Steam\steamapps\common\Wednesdays"
MANAGED = os.path.join(GAME, "Wednesdays_Data", "Managed")
CORE = os.path.join(ROOT, "配布用", "files", "BepInEx", "core")
OUT = os.path.join(ROOT, "配布用", "files", "BepInEx", "plugins", "WednesdaysJP", "WednesdaysJP.dll")
CSC = r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

names = ("mscorlib netstandard System System.Core UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule "
         "UnityEngine.TextRenderingModule UnityEngine.TextCoreFontEngineModule UnityEngine.ImageConversionModule "
         "UnityEngine.VideoModule Unity.TextMeshPro Assembly-CSharp").split()
refs = [os.path.join(MANAGED, n + ".dll") for n in names]
refs += [os.path.join(CORE, "BepInEx.dll"), os.path.join(CORE, "0Harmony.dll")]
os.makedirs(os.path.dirname(OUT), exist_ok=True)
args = ["-nologo", "-nostdlib", "-target:library", "-optimize", "-utf8output", "-nowarn:1701,1702",
        '-out:"%s"' % OUT] + ['-r:"%s"' % r for r in refs] + ['"%s"' % os.path.join(HERE, "WednesdaysJP.cs")]
rsp = os.path.join(tempfile.gettempdir(), "wednesdaysjp_build.rsp")
with open(rsp, "w", encoding="utf-8-sig") as f:
    f.write("\n".join(args))
r = subprocess.run([CSC, "-noconfig", "@" + rsp], capture_output=True)
print(r.stdout.decode("utf-8", "replace"))
print("ビルド成功: " + OUT if r.returncode == 0 else "ビルド失敗")
sys.exit(r.returncode)
