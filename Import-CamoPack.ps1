param(
    [string]$Source = 'D:\SPT\BepInEx\plugins\7Bpencil.WeaponCamoAndStickers\textures\camos',
    [string]$Destination = '',
    [int]$MaxSize = 1024,
    [long]$JpegQuality = 90,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if ([string]::IsNullOrWhiteSpace($Destination)) {
    $Destination = Join-Path $PSScriptRoot 'dist\BepInEx\plugins\MasteryCamo\textures\camos\pack'
}

if (-not (Test-Path -LiteralPath $Source)) {
    throw "Source directory not found: $Source"
}

$jpegCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() |
    Where-Object { $_.MimeType -eq 'image/jpeg' } |
    Select-Object -First 1
if (-not $jpegCodec) {
    throw 'JPEG image encoder not found'
}

$encParams = New-Object System.Drawing.Imaging.EncoderParameters(1)
$encParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, $JpegQuality)

New-Item -ItemType Directory -Force -Path $Destination | Out-Null

$files = Get-ChildItem -LiteralPath $Source -Recurse -File | Where-Object {
    $_.Extension -in @('.png', '.jpg', '.jpeg')
} | Sort-Object FullName

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$converted = 0
$skipped = 0
$failed = 0
[long]$sourceBytes = 0
[long]$destBytes = 0

foreach ($file in $files) {
    $sourceBytes += $file.Length
    $folderName = $file.Directory.Name
    $outSubDir = if ([string]::Equals($folderName, 'camos', [StringComparison]::OrdinalIgnoreCase)) {
        $Destination
    } else {
        Join-Path $Destination $folderName
    }
    New-Item -ItemType Directory -Force -Path $outSubDir | Out-Null

    $outPath = Join-Path $outSubDir ($file.BaseName + '.jpg')
    if (-not $Force -and (Test-Path -LiteralPath $outPath)) {
        $outInfo = Get-Item -LiteralPath $outPath
        if ($outInfo.LastWriteTimeUtc -ge $file.LastWriteTimeUtc) {
            $destBytes += $outInfo.Length
            $skipped++
            continue
        }
    }

    $srcImg = $null
    $dstBmp = $null
    $g = $null
    try {
        $srcImg = [System.Drawing.Image]::FromFile($file.FullName)
        $w = $srcImg.Width
        $h = $srcImg.Height
        $maxDim = [Math]::Max($w, $h)
        if ($maxDim -gt $MaxSize) {
            $scale = [double]$MaxSize / [double]$maxDim
            $dstW = [Math]::Max(2, [int][Math]::Round($w * $scale))
            $dstH = [Math]::Max(2, [int][Math]::Round($h * $scale))
        } else {
            $dstW = $w
            $dstH = $h
        }

        $dstBmp = New-Object System.Drawing.Bitmap($dstW, $dstH, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $g = [System.Drawing.Graphics]::FromImage($dstBmp)
        $g.Clear([System.Drawing.Color]::Black)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.DrawImage($srcImg, 0, 0, $dstW, $dstH)

        $dstBmp.Save($outPath, $jpegCodec, $encParams)
        $destBytes += (Get-Item -LiteralPath $outPath).Length
        $converted++
    } catch {
        $failed++
        Write-Warning "Failed '$($file.FullName)': $($_.Exception.Message)"
    } finally {
        if ($g) { $g.Dispose() }
        if ($dstBmp) { $dstBmp.Dispose() }
        if ($srcImg) { $srcImg.Dispose() }
    }
}

$sw.Stop()
$srcMB = [Math]::Round($sourceBytes / 1MB, 1)
$dstMB = [Math]::Round($destBytes / 1MB, 1)
Write-Output ("Imported {0} textures ({1} converted, {2} skipped, {3} failed): {4} MB -> {5} MB in {6:0.0}s -> {7}" -f `
    $files.Count, $converted, $skipped, $failed, $srcMB, $dstMB, $sw.Elapsed.TotalSeconds, $Destination)
