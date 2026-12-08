$ErrorActionPreference = 'Stop'
# rave was here. pixel by pixel.

Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$assetsDir = Join-Path $root "assets"
if (-not (Test-Path $assetsDir)) {
    New-Item -ItemType Directory -Path $assetsDir | Out-Null
}
$outIco = Join-Path $assetsDir "ConCon.ico"

$rows = @(
    "..OO........OO..",
    ".OWWO......OWWO.",
    ".OWPWO....OWPWO.",
    ".OWPWOOOOOOWPWO.",
    ".OWWWWWWWWWWWWO.",
    "OWWWWWWWWWWWWWWO",
    "OWWWHEWWWWHEWWWO",
    "OWWWEEWWWWEEWWWO",
    "OWPPWWWMMWWWPPWO",
    "OWWWWWWWWWWWWWWO",
    ".OWWWWWWWWWWWWO.",
    "..OOOOOOOOOOOO.."
)

$outlineColor = [System.Drawing.Color]::FromArgb(0xFF, 0x15, 0x11, 0x20)
$faceColor = [System.Drawing.Color]::FromArgb(0xFF, 0xFF, 0xF8, 0xF0)
$pinkColor = [System.Drawing.Color]::FromArgb(0xFF, 0xFF, 0x8F, 0xB3)
$eyeColor = [System.Drawing.Color]::FromArgb(0xFF, 0x24, 0x1E, 0x30)
$hiColor = [System.Drawing.Color]::FromArgb(0xFF, 0xFF, 0xFF, 0xFF)

$outlineBrush = New-Object System.Drawing.SolidBrush $outlineColor
$faceBrush = New-Object System.Drawing.SolidBrush $faceColor
$pinkBrush = New-Object System.Drawing.SolidBrush $pinkColor
$eyeBrush = New-Object System.Drawing.SolidBrush $eyeColor
$hiBrush = New-Object System.Drawing.SolidBrush $hiColor

$sizes = @(16, 32, 48, 64, 128, 256)
$frames = New-Object System.Collections.ArrayList

try {
    foreach ($size in $sizes) {
        $px = [int]($size / 16)
        $offsetY = 2 * $px

        $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::None

            for ($r = 0; $r -lt $rows.Count; $r++) {
                $row = $rows[$r]
                for ($c = 0; $c -lt $row.Length; $c++) {
                    $ch = $row[$c]
                    $brush = $null
                    if ($ch -eq 'O' -or $ch -eq 'M') {
                        $brush = $outlineBrush
                    }
                    elseif ($ch -eq 'W') {
                        $brush = $faceBrush
                    }
                    elseif ($ch -eq 'P') {
                        $brush = $pinkBrush
                    }
                    elseif ($ch -eq 'E') {
                        $brush = $eyeBrush
                    }
                    elseif ($ch -eq 'H') {
                        $brush = $hiBrush
                    }

                    if ($null -ne $brush) {
                        $g.FillRectangle($brush, ($c * $px), ($offsetY + $r * $px), $px, $px)
                    }
                }
            }
        }
        finally {
            $g.Dispose()
        }

        $ms = New-Object System.IO.MemoryStream
        try {
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            $pngBytes = $ms.ToArray()
            [void]$frames.Add(@{ Size = $size; Bytes = $pngBytes })
        }
        finally {
            $ms.Dispose()
            $bmp.Dispose()
        }
    }
}
finally {
    $outlineBrush.Dispose()
    $faceBrush.Dispose()
    $pinkBrush.Dispose()
    $eyeBrush.Dispose()
    $hiBrush.Dispose()
}

$fs = [System.IO.File]::Create($outIco)
$bw = New-Object System.IO.BinaryWriter $fs
try {
    # ICONDIR header
    $bw.Write([uint16]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]$frames.Count)

    $offset = 6 + (16 * $frames.Count)
    foreach ($frame in $frames) {
        $dim = if ($frame.Size -eq 256) { [byte]0 } else { [byte]$frame.Size }
        $bytes = $frame.Bytes

        $bw.Write($dim)
        $bw.Write($dim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([uint16]1)
        $bw.Write([uint16]32)
        $bw.Write([uint32]$bytes.Length)
        $bw.Write([uint32]$offset)

        $offset += $bytes.Length
    }

    foreach ($frame in $frames) {
        $bw.Write($frame.Bytes)
    }
}
finally {
    $bw.Dispose()
    $fs.Dispose()
}

$icoInfo = Get-Item $outIco
Write-Host ("Generated {0} ({1:N0} bytes, {2} sizes)" -f $icoInfo.FullName, $icoInfo.Length, $frames.Count)
