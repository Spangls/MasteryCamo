param(
    [string]$SptRoot = ''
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

    $stageDir = Join-Path $PSScriptRoot 'dist/BepInEx/plugins/MasteryCamo'
    $stageCamosTexDir = Join-Path $stageDir 'textures/camos'
    $stageStickersTexDir = Join-Path $stageDir 'textures/stickers'
    $stageCustomStickersDir = Join-Path $stageStickersTexDir 'custom'
    New-Item -ItemType Directory -Force -Path $stageDir, (Join-Path $stageDir 'camos'), (Join-Path $stageDir 'masks'), $stageCamosTexDir, $stageStickersTexDir, $stageCustomStickersDir | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Client/bin/Release/MasteryCamo.Client.dll') -Destination $stageDir -Force

    $sampleCamosDir = Join-Path $PSScriptRoot 'Assets/SampleCamos'
    if (Test-Path -LiteralPath $sampleCamosDir) {
        $camoFiles = Get-ChildItem -LiteralPath $sampleCamosDir -File
        if ($camoFiles.Count -gt 0) {
            $camoFiles | Copy-Item -Destination $stageCamosTexDir -Force
        }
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

    $stageServerDir = Join-Path $PSScriptRoot 'dist/SPT_Runtime/user/mods/MasteryCamo'
    $stageServerDbDir = Join-Path $stageServerDir 'db'
    New-Item -ItemType Directory -Force -Path $stageServerDir, $stageServerDbDir | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Server/bin/Release/net10.0/MasteryCamo.Server.dll') -Destination $stageServerDir -Force
    Copy-Item -Path (Join-Path $PSScriptRoot 'Server/db/*') -Destination $stageServerDbDir -Recurse -Force

    Write-Output "Built and staged MasteryCamo.Client.dll to $stageDir and MasteryCamo.Server.dll to $stageServerDir"
} finally {
    Pop-Location
}
