$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $unityCandidates = @(
        'C:\Program Files\Unity 2022.3.43f1\Editor\Unity.exe',
        'C:\Program Files\Unity\Hub\Editor\2022.3.43f1\Editor\Unity.exe',
        'C:\Program Files\Unity\Editor\Unity.exe'
    )

    $unityExe = $unityCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $unityExe) {
        throw "Unity 2022.3.43f1 Editor executable not found in standard paths."
    }

    $unityProject = Join-Path $PSScriptRoot 'Unity'
    if (-not (Test-Path -LiteralPath $unityProject)) {
        throw "Unity project not found at $unityProject"
    }

    $lockFile = Join-Path $unityProject 'Temp\UnityLockfile'
    if (Test-Path -LiteralPath $lockFile) {
        throw "Unity Editor appears to be open ($lockFile exists). Close Unity Editor before running batch build."
    }

    $logFile = Join-Path $unityProject 'Logs\build_shader.log'
    New-Item -ItemType Directory -Force -Path (Split-Path $logFile -Parent) | Out-Null

    Write-Output "Building shader AssetBundle using $unityExe ..."
    $proc = Start-Process -FilePath $unityExe -ArgumentList @(
        '-batchmode',
        '-quit',
        '-nographics',
        '-projectPath', "`"$unityProject`"",
        '-executeMethod', 'MasteryCamo.Editor.MasteryCamoBundleBuilder.BuildBatch',
        '-logFile', "`"$logFile`""
    ) -Wait -PassThru -NoNewWindow

    if ($proc.ExitCode -ne 0) {
        if (Test-Path -LiteralPath $logFile) {
            Get-Content $logFile | Select-String -Pattern 'Shader error|Error|Exception|MasteryCamo' | Select-Object -Last 30
        }
        throw "Unity batchmode exited with code $($proc.ExitCode). See $logFile"
    }

    if (Test-Path -LiteralPath $logFile) {
        $shaderErrors = Get-Content $logFile | Select-String -Pattern 'Shader error in|Error building|BuildFailedException|\[MasteryCamo\] Bundle build failed'
        if ($shaderErrors) {
            $shaderErrors | ForEach-Object { Write-Host $_.Line }
            throw "Shader/AssetBundle errors detected in $logFile"
        }
    }

    $bundlePath = Join-Path $PSScriptRoot 'Assets\Bundles\masterycamo_shaders.bundle'
    if (-not (Test-Path -LiteralPath $bundlePath)) {
        throw "Expected bundle not found at $bundlePath"
    }

    $size = (Get-Item -LiteralPath $bundlePath).Length
    if ($size -lt 1024) {
        throw "Bundle at $bundlePath is unexpectedly small ($size bytes)."
    }

    Write-Output "Shader bundle built OK: $bundlePath ($size bytes)"
} finally {
    Pop-Location
}
