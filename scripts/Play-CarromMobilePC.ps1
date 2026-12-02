<#
.SYNOPSIS
  1-Click Mobile-Ratio PC Preview Launcher for Carrom Clash (Unity 6.3).
  Launches Carrom Clash directly on Windows in a real phone aspect ratio (ZERO APK export!)
  OR opens the Unity 6.3 Editor with Device Simulator ready.

.EXAMPLE
  .\scripts\Play-CarromMobilePC.ps1
  .\scripts\Play-CarromMobilePC.ps1 -Device iphone
  .\scripts\Play-CarromMobilePC.ps1 -Device tall -Rebuild
  .\scripts\Play-CarromMobilePC.ps1 -OpenEditor
#>
param(
    [ValidateSet("pixel", "iphone", "compact", "tall")]
    [string]$Device = "pixel",
    [switch]$Rebuild,
    [switch]$OpenEditor,
    [switch]$ProdApi,
    [string]$ApiUrl = ""
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$ProjDir  = Join-Path $RepoRoot "unity\games\game_021_carrom_clash"
$ExePath  = Join-Path $ProjDir "Builds\Win64QA\CarromQaRunner.exe"
$UnityExe = "D:\Unity\Editors\6000.3.29f1\Editor\Unity.exe"

if ($OpenEditor) {
    Write-Host "Opening Carrom Clash in Unity 6.3 Editor (switch Game tab -> Simulator for 80+ phone frames)..." -ForegroundColor Cyan
    if (Get-Command unity -ErrorAction SilentlyContinue) {
        & unity open $ProjDir
    } else {
        Start-Process -FilePath $UnityExe -ArgumentList @("-projectPath", $ProjDir)
    }
    exit 0
}

$presets = @{
    pixel   = @{ W = 432; H = 960;  Label = "Android 20:9 (Pixel 8 / Galaxy S24 ratio)" }
    iphone  = @{ W = 444; H = 962;  Label = "iOS 19.5:9 (iPhone 15/16 Pro ratio)" }
    compact = @{ W = 480; H = 854;  Label = "Classic 16:9 Phone" }
    tall    = @{ W = 540; H = 1170; Label = "Hi-DPI Android 20:9 (Large Preview)" }
}
$p = $presets[$Device]

if ($Rebuild -or -not (Test-Path $ExePath)) {
    if (Test-Path (Join-Path $ProjDir "Temp\UnityLockfile")) {
        Write-Warning "Unity Editor is currently open on this project. Close Unity Editor first (or press Play in Unity's Device Simulator view directly!)."
        exit 1
    }
    Write-Host "Building fast Win64 GPU preview player (no APK export)..." -ForegroundColor Yellow
    $logFile = Join-Path $ProjDir "Builds\Win64QA\preview_rebuild.log"
    New-Item -ItemType Directory -Force -Path (Split-Path $logFile) | Out-Null
    $proc = Start-Process -FilePath $UnityExe -ArgumentList @(
        "-batchmode", "-nographics", "-quit",
        "-projectPath", $ProjDir,
        "-executeMethod", "Emperor.CarromClash.Editor.CarromAndroidBuilder.BuildWin64QaRunner",
        "-logFile", $logFile
    ) -Wait -PassThru -NoNewWindow
    if ($proc.ExitCode -ne 0) {
        Write-Error "Win64 preview build failed (exit $($proc.ExitCode)). Check $logFile"
        exit $proc.ExitCode
    }
}

$resolvedApiUrl = $ApiUrl
if (-not $ProdApi -and [string]::IsNullOrWhiteSpace($resolvedApiUrl)) {
    try {
        $health = Invoke-RestMethod -Uri "http://127.0.0.1:4201/health" -TimeoutSec 1 -ErrorAction Stop
        if ($health) {
            $resolvedApiUrl = "http://127.0.0.1:4201"
        }
    } catch {
        # Local API not running; falls back to configured CarromBuildConfig environment.
    }
}

$launchArgs = @(
    "-screen-width", "$($p.W)",
    "-screen-height", "$($p.H)",
    "-screen-fullscreen", "0"
)
if (-not [string]::IsNullOrWhiteSpace($resolvedApiUrl)) {
    $launchArgs += "-apiUrl=$resolvedApiUrl"
    Write-Host "Launching Carrom Clash Mobile Preview: $($p.Label) ($($p.W)x$($p.H)) -> API: $resolvedApiUrl" -ForegroundColor Green
} else {
    Write-Host "Launching Carrom Clash Mobile Preview: $($p.Label) ($($p.W)x$($p.H)) -> API: Production (AWS)" -ForegroundColor Green
}

Start-Process -FilePath $ExePath -ArgumentList $launchArgs
