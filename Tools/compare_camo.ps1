param(
    [string]$InputPath = '',
    [switch]$Latest,
    [string]$Ref = '',
    [ValidateSet('full', 'editor', 'menu', 'raid')][string]$Region = 'full',
    [string]$Crop = '',
    [int]$MaxFrames = 3,
    [double]$Fps = 0.5
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$capturesDir = 'd:\SPT\BepInEx\plugins\MasteryCamo\captures'
$ffmpeg = 'C:\Program Files\Lian-Li\L-Connect 3\x64\ffmpeg.exe'

if ($Latest -or [string]::IsNullOrWhiteSpace($InputPath)) {
    if (-not (Test-Path -LiteralPath $capturesDir)) {
        throw "Captures directory not found: $capturesDir"
    }
    $newest = Get-ChildItem -LiteralPath $capturesDir -Filter '*.png' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $newest) {
        throw "No PNG captures found in $capturesDir"
    }
    $InputPath = $newest.FullName
}

if (-not (Test-Path -LiteralPath $InputPath)) {
    throw "Input file not found: $InputPath"
}

function Get-Frames([string]$path, [string]$tag) {
    $ext = [System.IO.Path]::GetExtension($path).ToLowerInvariant()
    if ($ext -ne '.mp4' -and $ext -ne '.mov' -and $ext -ne '.mkv') {
        return @($path)
    }
    if (-not (Test-Path -LiteralPath $ffmpeg)) {
        throw "ffmpeg not found at $ffmpeg"
    }
    $tmpDir = Join-Path $env:TEMP ("masterycamo_compare_" + $tag)
    if (Test-Path -LiteralPath $tmpDir) {
        Remove-Item -LiteralPath $tmpDir -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null
    $fpsStr = $Fps.ToString([System.Globalization.CultureInfo]::InvariantCulture)
    & $ffmpeg -loglevel error -y -i $path -vf "fps=$fpsStr" -frames:v $MaxFrames (Join-Path $tmpDir 'f_%02d.png') 2>$null | Out-Null
    $frames = Get-ChildItem -LiteralPath $tmpDir -Filter 'f_*.png' | Sort-Object Name | ForEach-Object { $_.FullName }
    if (-not $frames) {
        throw "Failed to extract frames from $path"
    }
    return $frames
}

function Get-Bounds([int]$w, [int]$h, [string]$regionName, [string]$cropSpec) {
    if (-not [string]::IsNullOrWhiteSpace($cropSpec)) {
        $parts = $cropSpec.Split(',') | ForEach-Object { [int]$_.Trim() }
        if ($parts.Count -ne 4) {
            throw "Invalid -Crop format. Use x0,y0,x1,y1"
        }
        return @([Math]::Max(0, $parts[0]), [Math]::Max(0, $parts[1]), [Math]::Min($w, $parts[2]), [Math]::Min($h, $parts[3]))
    }
    switch ($regionName) {
        'editor' { return @([int]($w * 0.12), [int]($h * 0.32), [int]($w * 0.82), [int]($h * 0.75)) }
        'menu'   { return @([int]($w * 0.53), [int]($h * 0.40), [int]($w * 0.88), [int]($h * 0.76)) }
        'raid'   { return @([int]($w * 0.20), [int]($h * 0.52), [int]($w * 0.98), [int]($h * 0.98)) }
        default  { return @(0, 0, $w, $h) }
    }
}

function Measure-Camo([string]$imgPath, [string]$label, [string]$regionName, [string]$cropSpec) {
    $bmp = [System.Drawing.Bitmap]::new($imgPath)
    try {
        $b = Get-Bounds $bmp.Width $bmp.Height $regionName $cropSpec
        $x0 = $b[0]; $y0 = $b[1]; $x1 = $b[2]; $y1 = $b[3]
        $step = if (($x1 - $x0) -gt 900) { 2 } else { 1 }
        $n = 0; $sumR = 0.0; $sumG = 0.0; $sumB = 0.0; $sumL = 0.0; $sumS = 0.0; $sumV = 0.0
        $blueDom = 0; $magDom = 0; $darkPx = 0; $washedPx = 0

        for ($y = $y0; $y -lt $y1; $y += $step) {
            for ($x = $x0; $x -lt $x1; $x += $step) {
                $c = $bmp.GetPixel($x, $y)
                $r = $c.R / 255.0; $g = $c.G / 255.0; $bl = $c.B / 255.0
                $mx = [Math]::Max($r, [Math]::Max($g, $bl))
                $mn = [Math]::Min($r, [Math]::Min($g, $bl))
                if ($bl -gt 0.28 -and $bl -gt ($g + 0.08)) {
                    $n++
                    $sat = if ($mx -gt 0.001) { ($mx - $mn) / $mx } else { 0.0 }
                    $lum = 0.299 * $r + 0.587 * $g + 0.114 * $bl
                    $sumR += $c.R; $sumG += $c.G; $sumB += $c.B
                    $sumL += $lum; $sumS += $sat; $sumV += $mx
                    if ($r -lt $bl * 0.62) { $blueDom++ }
                    elseif ($r -gt $bl * 0.72) { $magDom++ }
                    if ($mx -lt 0.45) { $darkPx++ }
                    if ($c.R -gt 215 -and $c.G -gt 140 -and $c.B -gt 220) { $washedPx++ }
                }
            }
        }

        if ($n -eq 0) {
            return [PSCustomObject]@{
                Label = $label; Size = "$($bmp.Width)x$($bmp.Height)"; Px = 0; AvgRGB = '-'
                Lum = 0; Sat = 0; Val = 0; BluePct = 0; MagPct = 0; DarkPct = 0; WashPct = 0
            }
        }

        return [PSCustomObject]@{
            Label   = $label
            Size    = "$($bmp.Width)x$($bmp.Height)"
            Px      = $n
            AvgRGB  = ("{0:F0},{1:F0},{2:F0}" -f ($sumR / $n), ($sumG / $n), ($sumB / $n))
            Lum     = [Math]::Round($sumL / $n, 3)
            Sat     = [Math]::Round($sumS / $n, 3)
            Val     = [Math]::Round($sumV / $n, 3)
            BluePct = [Math]::Round(100.0 * $blueDom / $n, 1)
            MagPct  = [Math]::Round(100.0 * $magDom / $n, 1)
            DarkPct = [Math]::Round(100.0 * $darkPx / $n, 1)
            WashPct = [Math]::Round(100.0 * $washedPx / $n, 1)
        }
    } finally {
        $bmp.Dispose()
    }
}

$rows = @()
$inFrames = Get-Frames $InputPath 'in'
foreach ($f in $inFrames) {
    $rows += Measure-Camo $f ([System.IO.Path]::GetFileName($f)) $Region $Crop
}
if (-not [string]::IsNullOrWhiteSpace($Ref)) {
    if (-not (Test-Path -LiteralPath $Ref)) {
        throw "Reference file not found: $Ref"
    }
    $refFrames = Get-Frames $Ref 'ref'
    foreach ($rf in $refFrames) {
        $rows += Measure-Camo $rf ("REF:" + [System.IO.Path]::GetFileName($rf)) 'full' ''
    }
}

Write-Output "Input: $InputPath (Region=$Region)"
$rows | Format-Table Label, Size, Px, AvgRGB, Lum, Sat, Val, BluePct, MagPct, DarkPct, WashPct -AutoSize
