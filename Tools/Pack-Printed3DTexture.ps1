param(
    [string]$ColorPath = 'C:\Users\user\.gemini\antigravity\brain\f4a1c5b4-9797-4b71-a375-2e01df6ee775\scratch\mw4_3dprinted\rex_camo_3dprinted_colorB.png',
    [string]$NormalPath = 'C:\Users\user\.gemini\antigravity\brain\f4a1c5b4-9797-4b71-a375-2e01df6ee775\scratch\mw4_3dprinted\rex_camo_3dprinted_nogB_normal.png',
    [string]$GlossPath = 'C:\Users\user\.gemini\antigravity\brain\f4a1c5b4-9797-4b71-a375-2e01df6ee775\scratch\mw4_3dprinted\rex_camo_3dprinted_nogB_gloss.png',
    [string]$IconPath = 'C:\Users\user\.gemini\antigravity\brain\f4a1c5b4-9797-4b71-a375-2e01df6ee775\.user_uploaded\media_1798634615697_640000eb.jpg',
    [string]$OutDir = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Assets\SampleCamos'))
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

Add-Type -AssemblyName System.Drawing

$colBmp = [System.Drawing.Bitmap]::new($ColorPath)
$nrmBmp = [System.Drawing.Bitmap]::new($NormalPath)
$glsBmp = [System.Drawing.Bitmap]::new($GlossPath)
$outBmp = $null

try {
    $w = $colBmp.Width
    $h = $colBmp.Height
    if ($nrmBmp.Width -ne $w -or $nrmBmp.Height -ne $h -or $glsBmp.Width -ne $w -or $glsBmp.Height -ne $h) {
        throw "Dimension mismatch: color=${w}x${h}, normal=$($nrmBmp.Width)x$($nrmBmp.Height), gloss=$($glsBmp.Width)x$($glsBmp.Height)"
    }

    $outBmp = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)

    $sumR = 0L; $sumG = 0L; $sumB = 0L; $sumA = 0L
    $minR = 255; $maxR = 0; $minG = 255; $maxG = 0; $minB = 255; $maxB = 0; $minA = 255; $maxA = 0

    for ($y = 0; $y -lt $h; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            $cc = $colBmp.GetPixel($x, $y)
            $cn = $nrmBmp.GetPixel($x, $y)
            $cg = $glsBmp.GetPixel($x, $y)

            $r = [int][Math]::Round(($cc.R + $cc.G + $cc.B) / 3.0)
            $g = [int]$cn.R
            $b = 255 - [int]$cn.G # Flip DirectX +Y=down to Unity/OpenGL +Y=up
            $a = [int]$cg.R

            $outBmp.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($a, $r, $g, $b))

            $sumR += $r; $sumG += $g; $sumB += $b; $sumA += $a
            if ($r -lt $minR) { $minR = $r }; if ($r -gt $maxR) { $maxR = $r }
            if ($g -lt $minG) { $minG = $g }; if ($g -gt $maxG) { $maxG = $g }
            if ($b -lt $minB) { $minB = $b }; if ($b -gt $maxB) { $maxB = $b }
            if ($a -lt $minA) { $minA = $a }; if ($a -gt $maxA) { $maxA = $a }
        }
    }

    $n = [double]($w * $h)
    $wrapLR = 0; $intLR = 0; $wrapTB = 0; $intTB = 0
    $midX = [int]($w / 2); $midY = [int]($h / 2)
    for ($y = 0; $y -lt $h; $y++) {
        $p0 = $outBmp.GetPixel(0, $y); $p1 = $outBmp.GetPixel($w - 1, $y)
        $d = [Math]::Abs($p0.R - $p1.R) + [Math]::Abs($p0.G - $p1.G) + [Math]::Abs($p0.B - $p1.B) + [Math]::Abs($p0.A - $p1.A)
        if ($d -gt $wrapLR) { $wrapLR = $d }
        $m0 = $outBmp.GetPixel($midX, $y); $m1 = $outBmp.GetPixel($midX + 1, $y)
        $dm = [Math]::Abs($m0.R - $m1.R) + [Math]::Abs($m0.G - $m1.G) + [Math]::Abs($m0.B - $m1.B) + [Math]::Abs($m0.A - $m1.A)
        if ($dm -gt $intLR) { $intLR = $dm }
    }
    for ($x = 0; $x -lt $w; $x++) {
        $p0 = $outBmp.GetPixel($x, 0); $p1 = $outBmp.GetPixel($x, $h - 1)
        $d = [Math]::Abs($p0.R - $p1.R) + [Math]::Abs($p0.G - $p1.G) + [Math]::Abs($p0.B - $p1.B) + [Math]::Abs($p0.A - $p1.A)
        if ($d -gt $wrapTB) { $wrapTB = $d }
        $m0 = $outBmp.GetPixel($x, $midY); $m1 = $outBmp.GetPixel($x, $midY + 1)
        $dm = [Math]::Abs($m0.R - $m1.R) + [Math]::Abs($m0.G - $m1.G) + [Math]::Abs($m0.B - $m1.B) + [Math]::Abs($m0.A - $m1.A)
        if ($dm -gt $intTB) { $intTB = $dm }
    }

    $mapOut = Join-Path $OutDir 'printed_3d_map.png'
    $outBmp.Save($mapOut, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output ("Saved: $mapOut (${w}x${h}, Format32bppArgb, $((Get-Item -LiteralPath $mapOut).Length) bytes)")
    Write-Output ("  R (albedo): avg={0:F1} [{1}..{2}]" -f ($sumR / $n), $minR, $maxR)
    Write-Output ("  G (normX):  avg={0:F1} [{1}..{2}]" -f ($sumG / $n), $minG, $maxG)
    Write-Output ("  B (normY):  avg={0:F1} [{1}..{2}]" -f ($sumB / $n), $minB, $maxB)
    Write-Output ("  A (gloss):  avg={0:F1} [{1}..{2}]" -f ($sumA / $n), $minA, $maxA)
    Write-Output ("  WrapLR=$wrapLR (IntLR=$intLR) | WrapTB=$wrapTB (IntTB=$intTB)")

    # Verify horizontal groove flip at x=100, y=259..261
    Write-Output '  Groove flip check (x=100, y=259..261):'
    foreach ($yy in 259, 260, 261) {
        $px = $outBmp.GetPixel(100, $yy)
        Write-Output ("    y={0}: R={1} G(nx)={2} B(ny_GL)={3} A(gloss)={4}" -f $yy, $px.R, $px.G, $px.B, $px.A)
    }

    $thumbOut = Join-Path $OutDir 'printed_3d_thumb.png'
    $thumbBmp = [System.Drawing.Bitmap]::new(512, 512, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $gfx = [System.Drawing.Graphics]::FromImage($thumbBmp)
    try {
        $gfx.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $gfx.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $gfx.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $gfx.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality

        if (-not [string]::IsNullOrWhiteSpace($IconPath) -and (Test-Path -LiteralPath $IconPath)) {
            $iconImg = [System.Drawing.Image]::FromFile($IconPath)
            try {
                $gfx.DrawImage($iconImg, (New-Object System.Drawing.Rectangle(0, 0, 512, 512)))
            } finally {
                $iconImg.Dispose()
            }
            $thumbSrc = "icon ($IconPath)"
        } else {
            for ($y = 0; $y -lt $h; $y++) {
                for ($x = 0; $x -lt $w; $x++) {
                    $cc = $colBmp.GetPixel($x, $y)
                    $cg = $glsBmp.GetPixel($x, $y)
                    $mod = 0.85 + 0.25 * ($cg.R / 255.0)
                    $v = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round((($cc.R + $cc.G + $cc.B) / 3.0) * $mod)))
                    $thumbBmp.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($v, $v, $v))
                }
            }
            $thumbSrc = 'colorB modulated by gloss'
        }
    } finally {
        $gfx.Dispose()
    }
    $thumbBmp.Save($thumbOut, [System.Drawing.Imaging.ImageFormat]::Png)
    $thumbBmp.Dispose()
    Write-Output ("Saved: $thumbOut (512x512, Format24bppRgb, $((Get-Item -LiteralPath $thumbOut).Length) bytes) from $thumbSrc")
} finally {
    if ($outBmp) { $outBmp.Dispose() }
    $colBmp.Dispose()
    $nrmBmp.Dispose()
    $glsBmp.Dispose()
}
