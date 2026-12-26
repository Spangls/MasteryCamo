param(
    [switch]$Shader,
    [switch]$Client,
    [switch]$Deploy,
    [switch]$Server,
    [string]$SptRoot = 'D:\SPT_5'
)

$ErrorActionPreference = 'Stop'
$repoRoot = $PSScriptRoot
Push-Location $repoRoot
try {
    if (-not $Shader -and -not $Client -and -not $Deploy) {
        $Shader = $true
        $Client = $true
        $Deploy = $true
    }

    if ($Shader) {
        $lockFile = Join-Path $repoRoot 'Unity\Temp\UnityLockfile'
        if (Test-Path -LiteralPath $lockFile) {
            $unityProcs = Get-Process -Name 'Unity' -ErrorAction SilentlyContinue
            if (-not $unityProcs) {
                Remove-Item -LiteralPath $lockFile -Force
                Write-Output 'Removed stale UnityLockfile.'
            } else {
                throw "Unity Editor is running ($lockFile exists). Close it before running -Shader."
            }
        }

        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        & powershell -ExecutionPolicy Bypass -File (Join-Path $repoRoot 'build_shader.ps1')
        $shaderExit = $LASTEXITCODE
        $sw.Stop()
        if ($shaderExit -ne 0) {
            throw "build_shader.ps1 failed with exit code $shaderExit"
        }

        $logFile = Join-Path $repoRoot 'Unity\Logs\build_shader.log'
        if (Test-Path -LiteralPath $logFile) {
            $issues = Select-String -LiteralPath $logFile -Pattern 'Shader error|Shader warning'
            $errors = $issues | Where-Object { $_.Line -match 'Shader error' }
            $warnings = $issues | Where-Object { $_.Line -match 'Shader warning' }
            if ($warnings) {
                Write-Output "Shader warnings ($($warnings.Count)):"
                $warnings | Select-Object -Last 10 | ForEach-Object { Write-Output ('  ' + $_.Line.Trim()) }
            }
            if ($errors) {
                Write-Output "Shader errors ($($errors.Count)):"
                $errors | Select-Object -Last 20 | ForEach-Object { Write-Output ('  ' + $_.Line.Trim()) }
                throw 'Shader errors found in build_shader.log'
            }

            $summary = Select-String -LiteralPath $logFile -Pattern 'd3d11 \(total internal programs:|Compressed shader|compiled \d+ variants' | Select-Object -Last 12
            if ($summary) {
                Write-Output '--- Shader compile summary ---'
                $summary | ForEach-Object { Write-Output ('  ' + $_.Line.Trim()) }
            }
        }
        $builtBundle = Join-Path $repoRoot 'Assets\Bundles\masterycamo_shaders.bundle'
        $stagedBundleDir = Join-Path $repoRoot 'dist\BepInEx\plugins\MasteryCamo\bundles'
        if ((Test-Path -LiteralPath $builtBundle) -and (Test-Path -LiteralPath $stagedBundleDir)) {
            Copy-Item -LiteralPath $builtBundle -Destination (Join-Path $stagedBundleDir 'masterycamo_shaders.bundle') -Force
        }
        Write-Output ("Shader step finished in {0:N1}s" -f $sw.Elapsed.TotalSeconds)
    }

    if ($Client) {
        $swClient = [System.Diagnostics.Stopwatch]::StartNew()
        & powershell -ExecutionPolicy Bypass -File (Join-Path $repoRoot 'build.ps1') -SptRoot $SptRoot
        $buildExit = $LASTEXITCODE
        $swClient.Stop()
        if ($buildExit -ne 0) {
            throw "build.ps1 failed with exit code $buildExit"
        }
        Write-Output ("Client/Server build finished in {0:N1}s" -f $swClient.Elapsed.TotalSeconds)
    }

    if ($Deploy) {
        $distPlugins = Join-Path $repoRoot 'dist\BepInEx\plugins\MasteryCamo'
        $livePlugins = Join-Path $SptRoot 'BepInEx\plugins\MasteryCamo'
        $distBundle = Join-Path $distPlugins 'bundles\masterycamo_shaders.bundle'
        $liveBundleDir = Join-Path $livePlugins 'bundles'
        $liveBundle = Join-Path $liveBundleDir 'masterycamo_shaders.bundle'
        $distDll = Join-Path $distPlugins 'MasteryCamo.Client.dll'
        $liveDll = Join-Path $livePlugins 'MasteryCamo.Client.dll'

        $srcBundle = Join-Path $repoRoot 'Assets\Bundles\masterycamo_shaders.bundle'
        $deployBundle = $null
        if ((Test-Path -LiteralPath $srcBundle) -and (Test-Path -LiteralPath $distBundle)) {
            if ((Get-Item -LiteralPath $srcBundle).LastWriteTimeUtc -ge (Get-Item -LiteralPath $distBundle).LastWriteTimeUtc) {
                Copy-Item -LiteralPath $srcBundle -Destination $distBundle -Force
            }
            $deployBundle = $distBundle
        } elseif (Test-Path -LiteralPath $srcBundle) {
            $deployBundle = $srcBundle
        } elseif (Test-Path -LiteralPath $distBundle) {
            $deployBundle = $distBundle
        }

        if ($deployBundle) {
            New-Item -ItemType Directory -Force -Path $liveBundleDir | Out-Null
            Copy-Item -LiteralPath $deployBundle -Destination $liveBundle -Force
            $bi = Get-Item -LiteralPath $liveBundle
            Write-Output ("Deployed bundle: {0} ({1} bytes, {2:HH:mm:ss})" -f $bi.FullName, $bi.Length, $bi.LastWriteTime)
        } else {
            Write-Output "Skipped bundle (not found at $distBundle)."
        }

        $distCamosTex = Join-Path $distPlugins 'textures\camos'
        $liveCamosTex = Join-Path $livePlugins 'textures\camos'
        if (Test-Path -LiteralPath $distCamosTex) {
            New-Item -ItemType Directory -Force -Path $liveCamosTex | Out-Null
            $texFiles = Get-ChildItem -LiteralPath $distCamosTex -File -Filter '*.png'
            $copiedTex = 0
            foreach ($tf in $texFiles) {
                $dstTf = Join-Path $liveCamosTex $tf.Name
                if (-not (Test-Path -LiteralPath $dstTf) -or (Get-Item -LiteralPath $dstTf).Length -ne $tf.Length -or $tf.LastWriteTimeUtc -gt (Get-Item -LiteralPath $dstTf).LastWriteTimeUtc) {
                    Copy-Item -LiteralPath $tf.FullName -Destination $dstTf -Force
                    $copiedTex++
                }
            }
            if ($copiedTex -gt 0) {
                Write-Output ("Deployed camo textures: {0} updated file(s) -> {1}" -f $copiedTex, $liveCamosTex)
            }
        }

        if (Test-Path -LiteralPath $distDll) {
            $dllLocked = $false
            try {
                Copy-Item -LiteralPath $distDll -Destination $liveDll -Force -ErrorAction Stop
                $di = Get-Item -LiteralPath $liveDll
                Write-Output ("Deployed client DLL: {0} ({1} bytes, {2:HH:mm:ss})" -f $di.FullName, $di.Length, $di.LastWriteTime)
            } catch {
                $dllLocked = $true
                Write-Output ("Client DLL locked (restart EFT to update): {0}" -f $_.Exception.Message)
            }
            if ($dllLocked) {
                Write-Output 'NOTE: Bundle was updated; live Reload works for shader changes, EFT restart needed for DLL changes.'
            }
        }

        if ($Server) {
            $distSrv = Join-Path $repoRoot 'dist\SPT_Runtime\user\mods\MasteryCamo\MasteryCamo.Server.dll'
            $liveSrvDir = Join-Path $SptRoot 'SPT_Runtime\user\mods\MasteryCamo'
            $liveSrv = Join-Path $liveSrvDir 'MasteryCamo.Server.dll'
            if (Test-Path -LiteralPath $distSrv) {
                New-Item -ItemType Directory -Force -Path $liveSrvDir | Out-Null
                try {
                    Copy-Item -LiteralPath $distSrv -Destination $liveSrv -Force -ErrorAction Stop
                    $si = Get-Item -LiteralPath $liveSrv
                    Write-Output ("Deployed server DLL: {0} ({1} bytes, {2:HH:mm:ss})" -f $si.FullName, $si.Length, $si.LastWriteTime)
                } catch {
                    Write-Output ("Server DLL locked (restart SPT server to update): {0}" -f $_.Exception.Message)
                }
            }
        }

        $overridesDir = Join-Path $livePlugins 'camos\overrides'
        if (Test-Path -LiteralPath $overridesDir) {
            $ovFiles = Get-ChildItem -LiteralPath $overridesDir -Filter '*.json' -ErrorAction SilentlyContinue
            if ($ovFiles) {
                Write-Output ('Active overrides: ' + (($ovFiles | ForEach-Object { $_.Name }) -join ', '))
            }
        }
    }
} finally {
    Pop-Location
}
