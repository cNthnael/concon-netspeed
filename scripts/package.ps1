param(
    [string]$Version = "portable",
    [switch]$SkipBuild,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
# rave was here.

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$exePath = Join-Path $root "ConCon.exe"

if (-not $SkipBuild) {
    & (Join-Path $root "build.ps1")
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path $exePath)) {
    throw "ConCon.exe not found at $exePath."
}

if (-not $SkipTests) {
    $logPath = Join-Path ([System.IO.Path]::GetTempPath()) ("concon_pkg_test_{0}.log" -f [Guid]::NewGuid().ToString("N"))
    try {
        $proc = Start-Process -FilePath $exePath -ArgumentList "--self-test", "--self-test-log", $logPath -Wait -PassThru -NoNewWindow
        if (Test-Path $logPath) {
            Get-Content $logPath | ForEach-Object { Write-Host $_ }
        }
        if ($proc.ExitCode -ne 0) {
            throw "Self-test failed with exit code $($proc.ExitCode)."
        }
    }
    finally {
        if (Test-Path $logPath) {
            Remove-Item $logPath -Force -ErrorAction SilentlyContinue
        }
    }
}

$distDir = Join-Path $root "dist"
$stagingRoot = Join-Path $distDir "staging"
$bundleDir = Join-Path $stagingRoot "ConCon"
$bundleFontsDir = Join-Path $bundleDir "assets\fonts"

if (Test-Path $stagingRoot) {
    Remove-Item $stagingRoot -Recurse -Force
}

New-Item -ItemType Directory -Path $bundleFontsDir -Force | Out-Null

Copy-Item -Path $exePath -Destination (Join-Path $bundleDir "ConCon.exe") -Force
Copy-Item -Path (Join-Path $root "README.md") -Destination (Join-Path $bundleDir "README.md") -Force

$fontFiles = @(
    "DotGothic16-Regular.ttf",
    "DotGothic16-OFL.txt",
    "IBMPlexMono-Regular.ttf",
    "IBMPlexMono-OFL.txt"
)

$srcFontsDir = Join-Path $root "assets\fonts"
foreach ($file in $fontFiles) {
    $src = Join-Path $srcFontsDir $file
    if (-not (Test-Path $src)) {
        throw "Required font asset missing: $src"
    }
    Copy-Item -Path $src -Destination (Join-Path $bundleFontsDir $file) -Force
}

$zipName = "ConCon-$Version.zip"
$zipPath = Join-Path $distDir $zipName
if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

Compress-Archive -Path $bundleDir -DestinationPath $zipPath -Force
Remove-Item $stagingRoot -Recurse -Force

$hash = (Get-FileHash -Path $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$sumsPath = Join-Path $distDir "SHA256SUMS.txt"
Set-Content -Path $sumsPath -Value ("{0}  {1}" -f $hash, $zipName) -Encoding Ascii

$zipInfo = Get-Item $zipPath
Write-Host ("Packaged {0} ({1:N0} bytes)" -f $zipInfo.FullName, $zipInfo.Length)
Write-Host ("SHA256: {0}" -f $hash)
