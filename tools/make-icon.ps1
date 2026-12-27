# Draws the Mouse Manager Pro app icon (amber tile, mouse body, two side keys) and writes a multi-size .ico.
# Usage: powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/make-icon.ps1
Add-Type -AssemblyName System.Drawing

function New-RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($r * 2, [Math]::Min($w, $h))
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $tileColor = [System.Drawing.Color]::FromArgb(0xF0, 0xA0, 0x30)
    $glyphColor = [System.Drawing.Color]::FromArgb(0x1A, 0x12, 0x06)
    $tileBrush = New-Object System.Drawing.SolidBrush($tileColor)
    $glyphBrush = New-Object System.Drawing.SolidBrush($glyphColor)

    $g.FillPath($tileBrush, (New-RoundRect 0 0 $size $size ($size * 0.24)))

    # mouse body: capsule on the right of the tile
    $bw = $size * 0.34; $bh = $size * 0.68
    $bx = $size * 0.42; $by = ($size - $bh) / 2
    $g.FillPath($glyphBrush, (New-RoundRect $bx $by $bw $bh ($bw / 2)))

    # wheel slit in the tile colour
    $sw = [Math]::Max(1, $size * 0.05); $sh = $bh * 0.24
    $g.FillPath($tileBrush, (New-RoundRect ($bx + $bw / 2 - $sw / 2) ($by + $bh * 0.14) $sw $sh ($sw / 2)))

    # two side keys on the left edge
    $kw = $size * 0.13; $kh = $size * 0.17
    $g.FillPath($glyphBrush, (New-RoundRect ($size * 0.22) ($by + $bh * 0.16) $kw $kh ($kw * 0.35)))
    $g.FillPath($glyphBrush, (New-RoundRect ($size * 0.22) ($by + $bh * 0.50) $kw $kh ($kw * 0.35)))

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()
    $ms.Dispose(); $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = @()
foreach ($s in $sizes) { $images += ,(New-IconPng $s) }

$out = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\MouseMaster.App\assets\mousemaster.ico'
New-Item -ItemType Directory -Force -Path (Split-Path $out -Parent) | Out-Null

$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$images[$i].Length)
    $bw.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $bw.Write($img) }
$bw.Flush(); $bw.Dispose(); $fs.Dispose()
Write-Output "Wrote $out ($((Get-Item $out).Length) bytes, $($sizes.Count) sizes)"
