# Wednesdays 日本語化パッチ（Steam 版）のインストール／アンインストール
#   インストール.bat / アンインストール.bat から呼ばれます。
#   ゲームフォルダは Steam のライブラリ情報から探します。見つからなければ入力してもらいます。
param([switch]$Uninstall, [string]$Game = "")

$ErrorActionPreference = "Stop"
$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
$Files = Join-Path $Here "files"
$Backup = "WednesdaysJP_backup"
$Marker = "BepInEx_installed_by_patch.txt"
$Exe = "Wednesdays.exe"

function Test-Game($d) {
    return ($d -and (Test-Path (Join-Path $d $Exe)) -and (Test-Path (Join-Path $d "Wednesdays_Data")))
}

function Find-Game {
    $roots = @()
    foreach ($k in @("HKCU:\Software\Valve\Steam", "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam", "HKLM:\SOFTWARE\Valve\Steam")) {
        try {
            $p = Get-ItemProperty $k -ErrorAction Stop
            if ($p.SteamPath) { $roots += ($p.SteamPath -replace "/", "\") }
            if ($p.InstallPath) { $roots += $p.InstallPath }
        } catch { }
    }
    $roots += "C:\Program Files (x86)\Steam"
    $libs = @()
    foreach ($r in $roots) {
        $libs += $r
        $vdf = Join-Path $r "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw -Encoding UTF8), '"path"\s+"([^"]+)"')) {
                $libs += ($m.Groups[1].Value -replace "\\\\", "\")
            }
        }
    }
    foreach ($l in ($libs | Select-Object -Unique)) {
        $d = Join-Path $l "steamapps\common\Wednesdays"
        if (Test-Game $d) { return $d }
    }
    return ""
}

if (-not $Game) { $Game = Find-Game }
if ($Game) { Write-Host "ゲームフォルダ: $Game" }
while (-not (Test-Game $Game)) {
    if ($Game) { Write-Host "Wednesdays のフォルダではありません（$Exe と Wednesdays_Data がありません）: $Game" }
    $Game = (Read-Host "$Exe があるフォルダを入力してください（空欄で中止）").Trim('"', ' ')
    if (-not $Game) { Write-Host "中止しました。"; exit 1 }
}

while (Get-Process | Where-Object { $_.Path -and $_.Path.StartsWith($Game, [StringComparison]::OrdinalIgnoreCase) }) {
    Read-Host "ゲームが起動しています。ゲームを終了してから Enter を押してください"
}

$bak = Join-Path $Game $Backup

if ($Uninstall) {
    $bep = Join-Path $Game "BepInEx"
    $ours = Test-Path (Join-Path $bak $Marker)
    if ($ours) {
        foreach ($f in @("winhttp.dll", "doorstop_config.ini", ".doorstop_version")) {
            $p = Join-Path $Game $f
            if (Test-Path $p) { Remove-Item $p -Force }
        }
        if (Test-Path $bep) { Remove-Item $bep -Recurse -Force }
    } else {
        # もとから BepInEx が入っていた場合は、このパッチの分だけ取り除く
        foreach ($p in @("BepInEx\plugins\WednesdaysJP", "BepInEx\config\jp.ilovering.wednesdaysjp.cfg")) {
            $q = Join-Path $Game $p
            if (Test-Path $q) { Remove-Item $q -Recurse -Force }
        }
    }
    if (Test-Path $bak) {
        Get-ChildItem $bak -Recurse -File -Force | Where-Object { $_.Name -ne $Marker } | ForEach-Object {
            $dst = Join-Path $Game $_.FullName.Substring($bak.Length + 1)
            New-Item -ItemType Directory -Force (Split-Path -Parent $dst) | Out-Null
            Copy-Item $_.FullName $dst -Force
        }
        Remove-Item $bak -Recurse -Force
    }
    $readme = Join-Path $Game "Wednesdays日本語化パッチ_README.txt"
    if (Test-Path $readme) { Remove-Item $readme -Force }
    Write-Host "日本語化パッチを取り除きました。"
    Write-Host "言語を日本語にしていた場合は、次回の起動時にポルトガル語になります。設定の LANGUAGE で選び直してください。"
    exit 0
}

# インストール: 上書きするファイルは、初回だけ WednesdaysJP_backup に退避する
$installed = Test-Path (Join-Path $Game "BepInEx\plugins\WednesdaysJP")
if (-not $installed) {
    New-Item -ItemType Directory -Force $bak | Out-Null
    if (-not (Test-Path (Join-Path $Game "BepInEx"))) {
        Set-Content (Join-Path $bak $Marker) "このフォルダの BepInEx は日本語化パッチが入れたものです（アンインストールで消します）" -Encoding UTF8
    }
}
$n = 0
Get-ChildItem $Files -Recurse -File -Force | ForEach-Object {
    $rel = $_.FullName.Substring($Files.Length + 1)
    $dst = Join-Path $Game $rel
    $b = Join-Path $bak $rel
    if (-not $installed -and (Test-Path $dst) -and -not (Test-Path $b)) {
        New-Item -ItemType Directory -Force (Split-Path -Parent $b) | Out-Null
        Copy-Item $dst $b -Force
        $n++
    }
    New-Item -ItemType Directory -Force (Split-Path -Parent $dst) | Out-Null
    Copy-Item $_.FullName $dst -Force
}
Copy-Item (Join-Path $Here "README.txt") (Join-Path $Game "Wednesdays日本語化パッチ_README.txt") -Force
Write-Host "日本語化パッチを入れました（元のファイルの退避: $n 件）。"
Write-Host "ゲームを起動し、最初の言語選択（SELECT LANGUAGE）で日の丸の「日本語」を選んでください。"
Write-Host "タイトル画面の SETTiNGS → GENERAL → LANGUAGE でも切り替えられます。"
exit 0
