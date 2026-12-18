# creer-logo.ps1 - Génère le logo de HC-05 Pilote : logo.ico (16 à 256 px) et logo.png (256 px).
# Usage : powershell -ExecutionPolicy Bypass -File creer-logo.ps1 [dossier_de_sortie]
param([string]$Sortie = $PSScriptRoot)

Add-Type -AssemblyName System.Drawing

function New-Arrondi([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-Logo([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([System.Drawing.Color]::Transparent)

    # Fond : carré arrondi bleu nuit en dégradé
    $fond = New-Arrondi 0 0 ($s - 1) ($s - 1) ($s * 0.22)
    $deg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF 0, $s),
        ([System.Drawing.Color]::FromArgb(52, 73, 94)), ([System.Drawing.Color]::FromArgb(23, 32, 42))
    $g.FillPath($deg, $fond)

    # Pavé de 4 touches (Z en haut, Q S D en bas) ; Z est "appuyée" (verte)
    $k = $s * 0.22; $e = $s * 0.04; $r = [Math]::Max(1, $s * 0.05)
    $x0 = ($s - (3 * $k + 2 * $e)) / 2
    $yHaut = $s * 0.34; $yBas = $yHaut + $k + $e
    if ($s -le 24) { $k = $s * 0.25; $e = [Math]::Max(1, $s * 0.06); $x0 = ($s - (3 * $k + 2 * $e)) / 2; $yHaut = $s * 0.18; $yBas = $yHaut + $k + $e }
    $touches = @(
        @{ X = $x0 + $k + $e; Y = $yHaut; L = 'Z'; On = $true },
        @{ X = $x0;           Y = $yBas;  L = 'Q'; On = $false },
        @{ X = $x0 + $k + $e; Y = $yBas;  L = 'S'; On = $false },
        @{ X = $x0 + 2 * ($k + $e); Y = $yBas; L = 'D'; On = $false })
    $vert  = [System.Drawing.Color]::FromArgb(46, 204, 113)
    $blanc = [System.Drawing.Color]::FromArgb(236, 240, 241)
    $ombre = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(90, 0, 0, 0))
    foreach ($t in $touches) {
        if ($s -ge 32) {
            $po = New-Arrondi $t.X ($t.Y + $s * 0.02) $k $k $r
            $g.FillPath($ombre, $po)
        }
        $pt = New-Arrondi $t.X $t.Y $k $k $r
        $b = New-Object System.Drawing.SolidBrush ($(if ($t.On) { $vert } else { $blanc }))
        $g.FillPath($b, $pt)
        if ($s -ge 64) {
            $f = New-Object System.Drawing.Font 'Segoe UI', ($k * 0.52), ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
            $sf = New-Object System.Drawing.StringFormat
            $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
            $bt = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(23, 32, 42))
            $g.DrawString($t.L, $f, $bt, (New-Object System.Drawing.RectangleF $t.X, ($t.Y + $k * 0.04), $k, $k), $sf)
        }
    }

    # Symbole Bluetooth en haut à droite (à partir de 32 px)
    if ($s -ge 32) {
        $bw = $s * 0.13; $bh = $s * 0.24
        $bx = $s * 0.74; $by = $s * 0.065
        $pts = @(
            (New-Object System.Drawing.PointF ($bx), ($by + 0.25 * $bh)),
            (New-Object System.Drawing.PointF ($bx + $bw), ($by + 0.75 * $bh)),
            (New-Object System.Drawing.PointF ($bx + 0.5 * $bw), ($by + $bh)),
            (New-Object System.Drawing.PointF ($bx + 0.5 * $bw), ($by)),
            (New-Object System.Drawing.PointF ($bx + $bw), ($by + 0.25 * $bh)),
            (New-Object System.Drawing.PointF ($bx), ($by + 0.75 * $bh)))
        $stylo = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(93, 173, 226)), ([Math]::Max(1.5, $s * 0.028))
        $stylo.LineJoin = 'Round'; $stylo.StartCap = 'Round'; $stylo.EndCap = 'Round'
        $g.DrawLines($stylo, [System.Drawing.PointF[]]$pts)
    }

    $g.Dispose()
    return $bmp
}

# Image d'icône au format BMP classique (DIB 32 bits + masque AND vide) : lue partout, y compris par .NET.
function ConvertTo-DibIcone([System.Drawing.Bitmap]$bmp) {
    $w = $bmp.Width; $h = $bmp.Height
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $masque = [int]([Math]::Ceiling($w / 32.0) * 4) * $h
    $bw.Write([UInt32]40); $bw.Write([Int32]$w); $bw.Write([Int32]($h * 2))
    $bw.Write([UInt16]1); $bw.Write([UInt16]32); $bw.Write([UInt32]0)
    $bw.Write([UInt32]($w * $h * 4 + $masque)); $bw.Write([Int32]0); $bw.Write([Int32]0); $bw.Write([UInt32]0); $bw.Write([UInt32]0)
    for ($y = $h - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $bw.Write([byte]$c.B); $bw.Write([byte]$c.G); $bw.Write([byte]$c.R); $bw.Write([byte]$c.A)
        }
    }
    $bw.Write((New-Object byte[] $masque))
    $bw.Flush()
    return , $ms.ToArray()
}

# ICO multi-tailles : BMP jusqu'à 128 px, PNG pour 256 px (format standard depuis Windows Vista)
$tailles = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256
$images = foreach ($t in $tailles) {
    $bmp = New-Logo $t
    if ($t -ge 256) {
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $bmp.Save((Join-Path $Sortie 'logo.png'), [System.Drawing.Imaging.ImageFormat]::Png)
        $octets = $ms.ToArray()
    } else {
        $octets = ConvertTo-DibIcone $bmp
    }
    $bmp.Dispose()
    , $octets
}

$ico = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $ico
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$tailles.Count)
$offset = 6 + 16 * $tailles.Count
for ($i = 0; $i -lt $tailles.Count; $i++) {
    $t = $tailles[$i]
    $octet = [byte]$(if ($t -ge 256) { 0 } else { $t })
    $w.Write($octet); $w.Write($octet); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$images[$i].Length); $w.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $Sortie 'logo.ico'), $ico.ToArray())
Write-Host "OK : logo.ico et logo.png dans $Sortie"
