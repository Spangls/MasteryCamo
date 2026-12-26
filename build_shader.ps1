param(
    [string]$UnityExe = ''
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if ([string]::IsNullOrWhiteSpace($UnityExe) -and -not [string]::IsNullOrWhiteSpace($env:UNITY_EDITOR_EXE)) {
        $UnityExe = $env:UNITY_EDITOR_EXE
    }

    if ([string]::IsNullOrWhiteSpace($UnityExe)) {
        $unityCandidates = @(
            'C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Unity.exe',
            'C:\Program Files\Unity 6000.5.7f1\Editor\Unity.exe',
            'C:\Program Files\Unity 2022.3.43f1\Editor\Unity.exe',
            'C:\Program Files\Unity\Hub\Editor\2022.3.43f1\Editor\Unity.exe',
            'C:\Program Files\Unity\Editor\Unity.exe'
        )
        $UnityExe = $unityCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }

    if (-not $UnityExe -or -not (Test-Path -LiteralPath $UnityExe)) {
        throw 'Unity 6000.5.7f1 (or 2022.3.43f1) Editor executable not found. Pass -UnityExe <path> or set $env:UNITY_EDITOR_EXE.'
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
