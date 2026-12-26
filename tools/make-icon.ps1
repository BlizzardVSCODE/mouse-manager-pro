# Draws the MouseMaster app icon (gradient tile + mouse glyph) and writes a multi-size .ico.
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

    $tile = New-RoundRect 0 0 $size $size ($size * 0.24)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.RectangleF(0, 0, $size, $size)), [System.Drawing.Color]::FromArgb(0x4C, 0x8D, 0xFF), [System.Drawing.Color]::FromArgb(0x3D, 0xDC, 0x97), 50)
    $g.FillPath($grad, $tile)

    $bodyColor = [System.Drawing.Color]::FromArgb(0x06, 0x12, 0x2B)
    $bodyBrush = New-Object System.Drawing.SolidBrush($bodyColor)
    $bw = $size * 0.40; $bh = $size * 0.66; $bx = ($size - $bw) / 2; $by = $size * 0.17
    $body = New-RoundRect $bx $by $bw $bh ($bw / 2)
    $g.FillPath($bodyBrush, $body)

    $wheelBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0x3D, 0xDC, 0x97))
    $ww = $size * 0.10; $wh = $size * 0.21; $wx = ($size - $ww) / 2; $wy = $size * 0.26
    $wheel = New-RoundRect $wx $wy $ww $wh ($ww / 2)
    $g.FillPath($wheelBrush, $wheel)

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
$bw.Write([UInt16]0)            # reserved
$bw.Write([UInt16]1)            # type: icon
$bw.Write([UInt16]$sizes.Count) # image count
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]0)          # palette
    $bw.Write([byte]0)          # reserved
    $bw.Write([UInt16]1)        # planes
    $bw.Write([UInt16]32)       # bit count
    $bw.Write([UInt32]$images[$i].Length)
    $bw.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $bw.Write($img) }
$bw.Flush(); $bw.Dispose(); $fs.Dispose()
Write-Output "Wrote $out ($((Get-Item $out).Length) bytes, $($sizes.Count) sizes)"
