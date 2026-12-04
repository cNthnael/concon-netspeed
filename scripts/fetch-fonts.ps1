$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$fontsDir = Join-Path $root "assets\fonts"
if (-not (Test-Path $fontsDir)) {
    New-Item -ItemType Directory -Path $fontsDir | Out-Null
}

$files = @(
    @{
        Name = "DotGothic16-Regular.ttf"
        Url  = "https://raw.githubusercontent.com/google/fonts/main/ofl/dotgothic16/DotGothic16-Regular.ttf"
    },
    @{
        Name = "DotGothic16-OFL.txt"
        Url  = "https://raw.githubusercontent.com/google/fonts/main/ofl/dotgothic16/OFL.txt"
    },
    @{
        Name = "IBMPlexMono-Regular.ttf"
        Url  = "https://raw.githubusercontent.com/google/fonts/main/ofl/ibmplexmono/IBMPlexMono-Regular.ttf"
    },
    @{
        Name = "IBMPlexMono-OFL.txt"
        Url  = "https://raw.githubusercontent.com/google/fonts/main/ofl/ibmplexmono/OFL.txt"
    }
)

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

foreach ($item in $files) {
    $dest = Join-Path $fontsDir $item.Name
    if (-not (Test-Path $dest) -or (Get-Item $dest).Length -eq 0) {
        Write-Host ("Downloading {0}..." -f $item.Name)
        Invoke-WebRequest -Uri $item.Url -OutFile $dest -UseBasicParsing -TimeoutSec 30
    }
}

Get-ChildItem $fontsDir | Select-Object Name, Length | Format-Table -AutoSize
