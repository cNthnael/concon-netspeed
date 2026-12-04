$ErrorActionPreference = 'Stop'

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "csc.exe (.NET Framework 4.x) not found."
}

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$outExe = Join-Path $root "ConCon.exe"
$iconPath = Join-Path $root "assets\ConCon.ico"
if (-not (Test-Path $iconPath)) {
    & (Join-Path $root "scripts\generate-icon.ps1")
}

$vt323Path = Join-Path $root "assets\fonts\VT323-Regular.ttf"
$plexPath = Join-Path $root "assets\fonts\IBMPlexMono-Regular.ttf"
if (-not (Test-Path $vt323Path) -or -not (Test-Path $plexPath)) {
    & (Join-Path $root "scripts\fetch-fonts.ps1")
}

$sources = Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }

if (-not $sources -or $sources.Count -eq 0) {
    throw "No C# source files found in src\."
}

$args = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/win32icon:$iconPath",
    "/resource:$vt323Path,ConCon.Assets.VT323-Regular.ttf",
    "/resource:$plexPath,ConCon.Assets.IBMPlexMono-Regular.ttf",
    "/out:$outExe",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Core.dll"
) + $sources

& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}

$info = Get-Item $outExe
Write-Host ("Built {0} ({1:N0} bytes)" -f $info.FullName, $info.Length)
