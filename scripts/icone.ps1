# Dessine les icônes de l'appli dans assets\. À relancer seulement si le dessin change.
param([string]$Apercu)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$assets = Join-Path (Split-Path -Parent $PSScriptRoot) 'assets'

function New-RoundPen([Drawing.Color]$color, [float]$width) {
    $pen = New-Object Drawing.Pen $color, $width
    $pen.StartCap = 'Round'
    $pen.EndCap = 'Round'
    $pen
}

# Des lignes de texte qui deviennent du son, dans une grille de 256.
function New-Drawing([int]$size, [Drawing.Color]$lines, [Drawing.Color]$waves, [bool]$background) {
    $bitmap = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size / 256, $size / 256)

    if ($background) {
        $r = 116
        $path = New-Object Drawing.Drawing2D.GraphicsPath
        $path.AddArc(4, 4, $r, $r, 180, 90)
        $path.AddArc(252 - $r, 4, $r, $r, 270, 90)
        $path.AddArc(252 - $r, 252 - $r, $r, $r, 0, 90)
        $path.AddArc(4, 252 - $r, $r, $r, 90, 90)
        $path.CloseFigure()
        $from = New-Object Drawing.PointF 0, 0
        $to = New-Object Drawing.PointF 0, 256
        $fill = New-Object Drawing.Drawing2D.LinearGradientBrush $from, $to, ([Drawing.Color]::FromArgb(58, 66, 148)), ([Drawing.Color]::FromArgb(22, 24, 56))
        $g.FillPath($fill, $path)
    }
    else {
        # Sans fond, le dessin occupe toute la place.
        $g.TranslateTransform(128, 128)
        $g.ScaleTransform(1.34, 1.34)
        $g.TranslateTransform(-128, -128)
    }

    $small = $size -le 24
    $width = if ($small) { 26 } else { 20 }
    $gap = if ($small) { 48 } else { 42 }
    $text = New-RoundPen $lines $width
    $g.DrawLine($text, 56, 128 - $gap, 116, 128 - $gap)
    $g.DrawLine($text, 56, 128, 92, 128)
    $g.DrawLine($text, 56, 128 + $gap, 116, 128 + $gap)

    $sound = New-RoundPen $waves $width
    $radii = if ($small) { @(72) } else { @(42, 82) }
    foreach ($radius in $radii) {
        $g.DrawArc($sound, 116 - $radius, 128 - $radius, 2 * $radius, 2 * $radius, -42, 84)
    }

    $g.Dispose()
    $bitmap
}

function Save-Icon([string]$name, [int[]]$sizes, $lines, $waves, [bool]$background) {
    $images = foreach ($size in $sizes) {
        $bitmap = New-Drawing $size $lines $waves $background
        $stream = New-Object IO.MemoryStream
        $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
        if ($Apercu) { $bitmap.Save((Join-Path $Apercu "$name-$size.png")) }
        $bitmap.Dispose()
        , $stream.ToArray()
    }

    $writer = New-Object IO.BinaryWriter ([IO.File]::Create((Join-Path $assets "$name.ico")))
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $side = [byte]($sizes[$i] % 256)
        $writer.Write($side); $writer.Write($side); $writer.Write([uint16]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
        $offset += $images[$i].Length
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image) }
    $writer.Dispose()
}

$white = [Drawing.Color]::White
$black = [Drawing.Color]::FromArgb(28, 28, 28)
$sky = [Drawing.Color]::FromArgb(124, 170, 255)
$blue = [Drawing.Color]::FromArgb(0, 95, 184)

Save-Icon 'lecto' @(16, 20, 24, 32, 40, 48, 64, 128, 256) $white $sky $true
$tray = @(16, 20, 24, 32, 40, 48)
Save-Icon 'repos-sombre' $tray $white $white $false
Save-Icon 'repos-clair' $tray $black $black $false
Save-Icon 'lecture-sombre' $tray $sky $sky $false
Save-Icon 'lecture-clair' $tray $blue $blue $false
