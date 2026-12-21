param(
    [string]$SptRoot = '',
    [switch]$Package,
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'
if (-not $env:DOTNET_CLI_TELEMETRY_OPTOUT) { $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1' }

if ([string]::IsNullOrWhiteSpace($SptRoot) -and -not [string]::IsNullOrWhiteSpace($env:SPT_DIR)) {
    $SptRoot = $env:SPT_DIR
}
if ([string]::IsNullOrWhiteSpace($SptRoot)) {
    $candidate = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
    if (Test-Path -LiteralPath (Join-Path $candidate 'EscapeFromTarkov.exe')) {
        $SptRoot = $candidate
    }
}
if ([string]::IsNullOrWhiteSpace($SptRoot) -or -not (Test-Path -LiteralPath (Join-Path $SptRoot 'EscapeFromTarkov.exe'))) {
    throw 'Could not locate SPT root (EscapeFromTarkov.exe). Pass -SptRoot <path> or set $env:SPT_DIR.'
}

Push-Location $PSScriptRoot
try {
    $env:APPDATA = $env:TEMP
    $env:LOCALAPPDATA = $env:TEMP

    dotnet build Client/MasteryCamo.Client.csproj -c Release -v:minimal -m:1 --disable-build-servers -p:SptRoot="$SptRoot"
    if ($LASTEXITCODE -ne 0) { throw 'Client build failed' }

    dotnet build Server/MasteryCamo.Server.csproj -c Release -v:minimal -m:1 --disable-build-servers --configfile NuGet.Config -p:SptRoot="$SptRoot"
    if ($LASTEXITCODE -ne 0) { throw 'Server build failed' }

    & ./Tests/CheckClientHooks.ps1 -GameRoot $SptRoot -PluginDll (Join-Path $PSScriptRoot 'Client/bin/Release/MasteryCamo.Client.dll')
    if ($LASTEXITCODE -ne 0) { throw 'Hook verification failed' }

    $distRoot = Join-Path $PSScriptRoot 'dist'
    $stageDir = Join-Path $distRoot 'BepInEx/plugins/MasteryCamo'
    $stageServerDir = Join-Path $distRoot 'SPT_Runtime/user/mods/MasteryCamo'
    foreach ($cleanDir in @((Join-Path $distRoot 'BepInEx'), (Join-Path $distRoot 'SPT_Runtime'))) {
        if (Test-Path -LiteralPath $cleanDir) {
            Remove-Item -LiteralPath $cleanDir -Recurse -Force
        }
    }

    $stageCamosTexDir = Join-Path $stageDir 'textures/camos'
    $stageStickersTexDir = Join-Path $stageDir 'textures/stickers'
    $stageCustomStickersDir = Join-Path $stageStickersTexDir 'custom'
    New-Item -ItemType Directory -Force -Path $stageDir, (Join-Path $stageDir 'camos'), (Join-Path $stageDir 'masks'), $stageCamosTexDir, $stageStickersTexDir, $stageCustomStickersDir | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Client/bin/Release/MasteryCamo.Client.dll') -Destination $stageDir -Force

    $sampleCamosDir = Join-Path $PSScriptRoot 'Assets/SampleCamos'
    if (Test-Path -LiteralPath $sampleCamosDir) {
        Copy-Item -Path (Join-Path $sampleCamosDir '*') -Destination $stageCamosTexDir -Recurse -Force
    }

    $sampleStickersDir = Join-Path $PSScriptRoot 'Assets/SampleStickers'
    if (Test-Path -LiteralPath $sampleStickersDir) {
        $stickerFiles = Get-ChildItem -LiteralPath $sampleStickersDir -File
        if ($stickerFiles.Count -gt 0) {
            $stickerFiles | Copy-Item -Destination $stageStickersTexDir -Force
        }
    }

    $shaderBundle = Join-Path $PSScriptRoot 'Assets/Bundles/masterycamo_shaders.bundle'
    if (Test-Path -LiteralPath $shaderBundle) {
        $stageBundlesDir = Join-Path $stageDir 'bundles'
        New-Item -ItemType Directory -Force -Path $stageBundlesDir | Out-Null
        Copy-Item -LiteralPath $shaderBundle -Destination $stageBundlesDir -Force
    }

    $stageServerDbDir = Join-Path $stageServerDir 'db'
    New-Item -ItemType Directory -Force -Path $stageServerDir, $stageServerDbDir | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Server/bin/Release/net10.0/MasteryCamo.Server.dll') -Destination $stageServerDir -Force
    Copy-Item -Path (Join-Path $PSScriptRoot 'Server/db/*') -Destination $stageServerDbDir -Recurse -Force

    foreach ($metaFile in @('LICENSE', 'README.md')) {
        $srcMeta = Join-Path $PSScriptRoot $metaFile
        if (Test-Path -LiteralPath $srcMeta) {
            Copy-Item -LiteralPath $srcMeta -Destination $stageDir -Force
            Copy-Item -LiteralPath $srcMeta -Destination $stageServerDir -Force
        }
    }

    Write-Output "Built and staged MasteryCamo.Client.dll to $stageDir and MasteryCamo.Server.dll to $stageServerDir"

    if ($Package) {
        $7zExe = (Get-Command '7z' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -First 1)
        if (-not $7zExe -and (Test-Path -LiteralPath 'C:\Program Files\7-Zip\7z.exe')) { $7zExe = 'C:\Program Files\7-Zip\7z.exe' }
        if (-not $7zExe -and (Test-Path -LiteralPath 'C:\Program Files (x86)\7-Zip\7z.exe')) { $7zExe = 'C:\Program Files (x86)\7-Zip\7z.exe' }

        $out7z = Join-Path $distRoot "MasteryCamo-$Version.7z"
        $outZip = Join-Path $distRoot "MasteryCamo-$Version.zip"
        foreach ($oldPkg in @($out7z, $outZip)) {
            if (Test-Path -LiteralPath $oldPkg) { Remove-Item -LiteralPath $oldPkg -Force }
        }

        Push-Location $distRoot
        try {
            if ($7zExe) {
                & $7zExe a -t7z -mx=9 $out7z 'BepInEx' 'SPT_Runtime'
                if ($LASTEXITCODE -ne 0) { throw '7-Zip packaging failed' }
                $pkgInfo = Get-Item -LiteralPath $out7z
            } else {
                Compress-Archive -Path 'BepInEx', 'SPT_Runtime' -DestinationPath $outZip -CompressionLevel Optimal -Force
                $pkgInfo = Get-Item -LiteralPath $outZip
            }
            $sizeMb = [Math]::Round($pkgInfo.Length / 1MB, 2)
            Write-Output "Packaged release archive: $($pkgInfo.FullName) ($sizeMb MB)"
        } finally {
            Pop-Location
        }
    }
} finally {
    Pop-Location
}
