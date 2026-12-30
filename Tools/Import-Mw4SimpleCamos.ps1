param(
    [string]$SourceRoot = 'd:\SPT_5\_src\_ref_camos\MW4_camo_viewer',
    [string]$OutDir = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Assets\SampleCamos'))
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

Add-Type -AssemblyName System.Drawing

function Pack-RgbaMap([string]$ColorPath, [string]$NormalPath, [string]$GlossPath, [string]$OutPath) {
    $col = [System.Drawing.Bitmap]::new($ColorPath)
    $nrm = [System.Drawing.Bitmap]::new($NormalPath)
    $gls = [System.Drawing.Bitmap]::new($GlossPath)
    $out = $null
    try {
        $w = $col.Width
        $h = $col.Height
        if ($nrm.Width -ne $w -or $nrm.Height -ne $h -or $gls.Width -ne $w -or $gls.Height -ne $h) {
            throw "Dimension mismatch for ${OutPath}: color=${w}x${h}, normal=$($nrm.Width)x$($nrm.Height), gloss=$($gls.Width)x$($gls.Height)"
        }
        $out = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        for ($y = 0; $y -lt $h; $y++) {
            for ($x = 0; $x -lt $w; $x++) {
                $cc = $col.GetPixel($x, $y)
                $cn = $nrm.GetPixel($x, $y)
                $cg = $gls.GetPixel($x, $y)
                $r = [int][Math]::Round(($cc.R + $cc.G + $cc.B) / 3.0)
                $g = [int]$cn.R
                $b = 255 - [int]$cn.G # Flip DirectX +Y=down to Unity/OpenGL +Y=up
                $a = [int]$cg.R
                $out.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($a, $r, $g, $b))
            }
        }
        $out.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
        Write-Output ("Packed: {0} ({1}x{2}, {3} bytes)" -f (Split-Path $OutPath -Leaf), $w, $h, (Get-Item -LiteralPath $OutPath).Length)
    } finally {
        if ($out) { $out.Dispose() }
        $col.Dispose()
        $nrm.Dispose()
        $gls.Dispose()
    }
}

$directCopies = @(
    @{ Src = 'base-h\rex_camo_base_h_02\rex_camo_base_h_02_colorA.png'; Dst = 'mw4_bubblegum_ops_l1.png' },
    @{ Src = 'base-c\rex_camo_base_c_06\rex_camo_base_c_06_colorA.png'; Dst = 'mw4_sunset_tropic_l1.png' },
    @{ Src = 'base-c\rex_camo_base_c_06\rex_camo_base_c_06_colorB.png'; Dst = 'mw4_sunset_tropic_l2.png' },
    @{ Src = 'base-k\rex_camo_base_k_03\rex_camo_base_k_03_colorB.png'; Dst = 'mw4_frosted_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_03\rex_camo_base_i_03_colorA.png'; Dst = 'mw4_sticker_shock_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_03\rex_camo_base_i_03_colorB.png'; Dst = 'mw4_sticker_shock_l2.png' },
    @{ Src = 'base-h\rex_camo_base_h_01\rex_camo_base_h_01_colorA.png'; Dst = 'mw4_oni_l1.png' },
    @{ Src = 'base-e\rex_camo_base_e_09\rex_camo_base_e_09_colorA.png'; Dst = 'mw4_fire_topo_l1.png' },
    @{ Src = 'base-e\rex_camo_base_e_09\rex_camo_base_e_09_colorB.png'; Dst = 'mw4_fire_topo_l2.png' },
    @{ Src = 'base-h\rex_camo_base_h_07\rex_camo_base_h_07_colorA.png'; Dst = 'mw4_hot_rod_l1.png' },
    @{ Src = 'base-j\rex_camo_base_j_03\rex_camo_base_j_03_colorA.png'; Dst = 'mw4_urban_flamingo_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_09\rex_camo_base_i_09_colorA.png'; Dst = 'mw4_currents_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_09\rex_camo_base_i_09_colorB.png'; Dst = 'mw4_currents_l2.png' },
    @{ Src = 'base-e\rex_camo_base_e_08\rex_camo_base_e_08_colorA.png'; Dst = 'mw4_black_topo_thumb.png' }
)

foreach ($item in $directCopies) {
    $srcPath = Join-Path $SourceRoot $item.Src
    if (-not (Test-Path -LiteralPath $srcPath)) {
        throw "Missing source PNG: $srcPath"
    }
    $dstPath = Join-Path $OutDir $item.Dst
    Copy-Item -LiteralPath $srcPath -Destination $dstPath -Force
    Write-Output ("Copied: {0} ({1} bytes)" -f $item.Dst, (Get-Item -LiteralPath $dstPath).Length)
}

# Disperse (base-e/rex_camo_base_e_10) packed RGBA maps + boosted swatch thumbnail
$dispDir = Join-Path $SourceRoot 'base-e\rex_camo_base_e_10'
Pack-RgbaMap (Join-Path $dispDir 'rex_camo_base_e_10_colorA.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogA_normal.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogA_gloss.png') (Join-Path $OutDir 'mw4_disperse_l1_map.png')
Pack-RgbaMap (Join-Path $dispDir 'rex_camo_base_e_10_colorB.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogB_normal.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogB_gloss.png') (Join-Path $OutDir 'mw4_disperse_l2_map.png')

$dCol = [System.Drawing.Bitmap]::new((Join-Path $dispDir 'rex_camo_base_e_10_colorA.png'))
$dGls = [System.Drawing.Bitmap]::new((Join-Path $dispDir 'rex_camo_base_e_10_nogA_gloss.png'))
$dThumb = [System.Drawing.Bitmap]::new(512, 512, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
try {
    for ($y = 0; $y -lt 512; $y++) {
        for ($x = 0; $x -lt 512; $x++) {
            $cc = $dCol.GetPixel($x, $y)
            $cg = $dGls.GetPixel($x, $y)
            $gray = ($cc.R + $cc.G + $cc.B) / 3.0
            $v = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round($gray * 1.6 + $cg.R * 0.28)))
            $dThumb.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($v, $v, $v))
        }
    }
    $thumbPath = Join-Path $OutDir 'mw4_disperse_thumb.png'
    $dThumb.Save($thumbPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output ("Saved: mw4_disperse_thumb.png (512x512, {0} bytes)" -f (Get-Item -LiteralPath $thumbPath).Length)
} finally {
    $dThumb.Dispose()
    $dGls.Dispose()
    $dCol.Dispose()
}

# Black Topo (base-e/rex_camo_base_e_08) packed RGBA maps
$btDir = Join-Path $SourceRoot 'base-e\rex_camo_base_e_08'
Pack-RgbaMap (Join-Path $btDir 'rex_camo_base_e_08_colorA.png') (Join-Path $btDir 'rex_camo_base_e_08_nogA_normal.png') (Join-Path $btDir 'rex_camo_base_e_08_nogA_gloss.png') (Join-Path $OutDir 'mw4_black_topo_l1_map.png')
Pack-RgbaMap (Join-Path $btDir 'rex_camo_base_e_08_colorB.png') (Join-Path $btDir 'rex_camo_base_e_08_nogB_normal.png') (Join-Path $btDir 'rex_camo_base_e_08_nogB_gloss.png') (Join-Path $OutDir 'mw4_black_topo_l2_map.png')

$count = (Get-ChildItem -LiteralPath $OutDir -Filter 'mw4_*.png').Count
Write-Output "Done. Total mw4_*.png in ${OutDir}: $count"
