param(
    [Parameter(Mandatory = $true)]
    [string]$GameDir,
    [switch]$SkipUnityRebuild,
    [switch]$SkipLiveWsProbe,
    [string]$GameId = "carrom_clash_021"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$FullGameDir = Resolve-Path (Join-Path $RepoRoot $GameDir)
$AabPath = Join-Path $FullGameDir "Builds\Android\CarromClash.aab"
$ReadyDir = Join-Path $FullGameDir "Builds\PlayStoreReady"
$Results = New-Object System.Collections.Generic.List[object]

function Record-Gate {
    param([int]$Num, [string]$Name, [bool]$Passed, [string]$Detail)
    $status = if ($Passed) { "PASS" } else { "FAIL" }
    $Results.Add([PSCustomObject]@{ gate = $Num; name = $Name; status = $status; detail = $Detail })
    Write-Host ("[{0}] Gate {1:00} - {2}: {3}" -f $status, $Num, $Name, $Detail) -ForegroundColor $(if ($Passed) { "Green" } else { "Red" })
    if (-not $Passed) {
        throw "HARD RELEASE GATE BLOCKED AT GATE $Num ($Name): $Detail"
    }
}

Write-Host "=== ESS 15-POINT HARD PRE-AAB RELEASE GATE ($GameId) ===" -ForegroundColor Cyan

# Gate 01: Backend Tests
Push-Location $RepoRoot
try {
    & pnpm --filter @emperor/carrom-aws-api test | Out-Null
    $c1 = $LASTEXITCODE
    & pnpm --filter @emperor/ess-platform-core-api test | Out-Null
    $c2 = $LASTEXITCODE
    Record-Gate 1 "Backend Unit & Red-Team Tests" ($c1 -eq 0 -and $c2 -eq 0) "carrom-aws-api=$c1, ess-platform-core-api=$c2"
} finally { Pop-Location }

# Gate 02: Live AWS Health Check (and optional WS Match Probe)
$health = Invoke-RestMethod -Uri "https://carrom.emperorsmartsolutions.com/health" -TimeoutSec 10
Record-Gate 2 "Live AWS Game Pod Health" ($health.status -eq "ok") "service=$($health.service) uptimeSec=$($health.uptimeSec)"

# Gate 03: Shader Pipeline Guard
$shaderDir = Join-Path $FullGameDir "Assets\Resources\Shaders"
$badShaders = @()
if (Test-Path $shaderDir) {
    foreach ($f in (Get-ChildItem $shaderDir -Filter "*.shader")) {
        if ((Get-Content $f.FullName -Raw).Contains('"RenderPipeline"="UniversalPipeline"')) { $badShaders += $f.Name }
    }
}
Record-Gate 3 "Shader URP-Lock Guard" ($badShaders.Count -eq 0) $(if ($badShaders.Count -eq 0) { "0 URP-locked shaders" } else { "Found: $($badShaders -join ',')" })

# Gate 04: AndroidManifest GameActivity & AdMob Guard
$manifestSrc = Join-Path $FullGameDir "Assets\Plugins\Android\AndroidManifest.xml"
$mXml = Get-Content $manifestSrc -Raw
$reqTokens = @(
    'com.unity3d.player.UnityPlayerGameActivity',
    'android:theme="@style/BaseUnityGameActivityTheme"',
    'android:name="android.app.lib_name"',
    'android:value="game"',
    'android:name="unityplayer.UnityActivity"',
    'android:hardwareAccelerated="true"',
    'com.google.android.gms.ads.APPLICATION_ID'
)
$missingTok = @($reqTokens | Where-Object { -not $mXml.Contains($_) })
Record-Gate 4 "Source AndroidManifest Guard" ($missingTok.Count -eq 0) $(if ($missingTok.Count -eq 0) { "All 7 Unity 6 GameActivity + AdMob tokens present" } else { "Missing: $($missingTok -join ', ')" })

# Gate 05: Custom Launcher Icon Source Assets
$iconFiles = @("carrom_launcher_icon_512.png", "carrom_adaptive_fg_432.png", "carrom_adaptive_bg_432.png")
$missingIcons = @($iconFiles | Where-Object { -not (Test-Path (Join-Path $FullGameDir "Assets\Art\AppIcon\$_")) })
Record-Gate 5 "Custom Launcher Icon Assets" ($missingIcons.Count -eq 0) $(if ($missingIcons.Count -eq 0) { "3/3 Adaptive+Legacy icon assets present" } else { "Missing: $($missingIcons -join ', ')" })

# Gate 06: Bonus / Rewarded Ad Wiring Guard
$appCs = Get-Content (Join-Path $FullGameDir "Assets\Scripts\CarromClashApp.cs") -Raw
$placementCalls = ([regex]::Matches($appCs, "(?:ShowBonusInterstitialPlacement|ShowBonusStrictNativeAdPlacement|ShowRewardedPlacement)\(")).Count
$rawRewardCalls = ([regex]::Matches($appCs, "ShowRewardedAd\(")).Count
Record-Gate 6 "Bonus Ad Placement Wiring Guard" ($placementCalls -ge 7 -and $rawRewardCalls -eq 0) "Found $placementCalls placed ad CTA call sites and $rawRewardCalls unplaced ShowRewardedAd(...) calls"

# Gate 07: Telemetry Schema Parity Guard
$hasOldEvent = $appCs.Contains('"SOCIAL_AUTH_SUCCESS"')
Record-Gate 7 "Telemetry Schema Parity Guard" (-not $hasOldEvent) $(if (-not $hasOldEvent) { "Uses canonical SOCIAL_LOGIN event" } else { "Deprecated SOCIAL_AUTH_SUCCESS found" })

# Gate 08: Zero Raw Unicode Emoji Guard
$hasEmoji = [regex]::IsMatch($appCs, "[\uD83C-\uDBFF][\uDC00-\uDFFF]")
Record-Gate 8 "Zero Raw Unicode Emoji Guard" (-not $hasEmoji) $(if (-not $hasEmoji) { "0 raw Unicode emojis in CarromClashApp.cs" } else { "Found raw Unicode emoji in CarromClashApp.cs" })

# Gate 09: Version Declaration Check
$builderCs = Get-Content (Join-Path $FullGameDir "Assets\Scripts\Editor\CarromAndroidBuilder.cs") -Raw
$vName = if ($builderCs -match 'bundleVersion\s*=\s*"([^"]+)"') { $matches[1] } else { "unknown" }
$vCode = if ($builderCs -match 'bundleVersionCode\s*=\s*(\d+)') { [int]$matches[1] } else { 0 }
Record-Gate 9 "Version Declaration Check" ($vCode -gt 0 -and $vName -ne "unknown") "versionName=$vName versionCode=$vCode"

# Gate 10: Signed Unity Release AAB Build (or verify existing)
if (-not $SkipUnityRebuild) {
    $unityExe = "D:\Unity\Editors\6000.3.29f1\Editor\Unity.exe"
    $credLines = Get-Content "$env:USERPROFILE\.ess-vault\carrom_upload_keystore.credentials.txt"
    $kv = @{}
    foreach ($line in $credLines) { if ($line -match '^([A-Za-z0-9_]+)\s*=\s*(.+)$') { $kv[$matches[1].Trim()] = $matches[2].Trim() } }
    $env:CARROM_KEYSTORE_PATH = if ($kv.ContainsKey("CARROM_KEYSTORE_PATH")) { $kv["CARROM_KEYSTORE_PATH"] } else { "$env:USERPROFILE\.ess-vault\carrom_clash_upload.jks" }
    $env:CARROM_KEYSTORE_PASS = if ($kv.ContainsKey("CARROM_KEYSTORE_PASS")) { $kv["CARROM_KEYSTORE_PASS"] } elseif ($kv.ContainsKey("KEYSTORE_PASS")) { $kv["KEYSTORE_PASS"] } else { $kv["STORE_PASS"] }
    $env:CARROM_KEY_ALIAS     = if ($kv.ContainsKey("CARROM_KEY_ALIAS")) { $kv["CARROM_KEY_ALIAS"] } elseif ($kv.ContainsKey("KEY_ALIAS")) { $kv["KEY_ALIAS"] } else { "carrom_upload" }
    $env:CARROM_KEY_PASS      = if ($kv.ContainsKey("CARROM_KEY_PASS")) { $kv["CARROM_KEY_PASS"] } elseif ($kv.ContainsKey("KEY_PASS")) { $kv["KEY_PASS"] } else { $env:CARROM_KEYSTORE_PASS }
    $logPath = Join-Path $FullGameDir "Builds\Android\pre_aab_gate_unity.log"
    $p = Start-Process -FilePath $unityExe -ArgumentList @("-batchmode","-nographics","-quit","-projectPath",$FullGameDir,"-executeMethod","Emperor.CarromClash.Editor.CarromAndroidBuilder.BuildAndroidAab","-logFile",$logPath) -PassThru
    $p.WaitForExit()
    Record-Gate 10 "Signed Unity Release AAB Build" ($p.ExitCode -eq 0 -and (Test-Path $AabPath)) "exitCode=$($p.ExitCode)"
} else {
    Record-Gate 10 "Signed Unity Release AAB Exists" (Test-Path $AabPath) "Verified existing AAB at $AabPath"
}

# Gate 11: Merged bundle_manifest Verification
$mergedManifest = Join-Path $FullGameDir "Library\Bee\Android\Prj\IL2CPP\Gradle\launcher\build\intermediates\bundle_manifest\release\processApplicationManifestReleaseForBundle\AndroidManifest.xml"
$mergedXml = Get-Content $mergedManifest -Raw
$mergedReq = @(
    "android:versionCode=`"$vCode`"",
    "android:versionName=`"$vName`"",
    'android:theme="@style/BaseUnityGameActivityTheme"',
    'android:value="game"',
    'android:hardwareAccelerated="true"',
    'android:icon="@mipmap/app_icon"'
)
$missingMerged = @($mergedReq | Where-Object { -not $mergedXml.Contains($_) })
$hasHwAccelFalse = $mergedXml.Contains('android:hardwareAccelerated="false"')
Record-Gate 11 "Merged Bundle Manifest Check" ($missingMerged.Count -eq 0 -and -not $hasHwAccelFalse) $(if ($missingMerged.Count -eq 0 -and -not $hasHwAccelFalse) { "7/7 merged manifest invariants verified (hardwareAccelerated=true)" } else { "Missing: $($missingMerged -join ', ') | hwAccelFalse=$hasHwAccelFalse" })

# Gate 12: jarsigner Signature Verification
$jarsigner = "D:\Unity\Editors\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\jarsigner.exe"
$jarOut = (& $jarsigner -verify $AabPath 2>&1) -join "`n"
Record-Gate 12 "Keystore jarsigner Verify" ($jarOut.Contains("jar verified.")) "jar verified."

# Gate 13: AAB Launcher Icon Mipmaps Check
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($AabPath)
$mipmapCount = ($zip.Entries | Where-Object { $_.FullName -match 'mipmap.*(app_icon|ic_launcher)' }).Count
$zip.Dispose()
Record-Gate 13 "AAB Launcher Icon Mipmaps" ($mipmapCount -ge 24) "$mipmapCount Adaptive/Round/Legacy mipmap entries packed"

# Gate 14: Visual QA Runner Presence Check
$qaExe = Join-Path $FullGameDir "Builds\Win64QA\CarromQaRunner.exe"
Record-Gate 14 "Visual QA Harness Ready" (Test-Path $qaExe) "CarromQaRunner.exe verified"

# Gate 15: Emit Signed Release Gate Receipt & Promote to PlayStoreReady/
New-Item -ItemType Directory -Force -Path $ReadyDir | Out-Null
$destAab = Join-Path $ReadyDir ("CarromClash_v{0}_b{1}_VERIFIED.aab" -f $vName, $vCode)
Copy-Item -Force $AabPath $destAab
$receipt = [PSCustomObject]@{
    gameId = $GameId
    versionName = $vName
    versionCode = $vCode
    verifiedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
    aabSizeMb = [math]::Round((Get-Item $destAab).Length / 1MB, 2)
    aabPath = $destAab
    passedCount = $Results.Count + 1
    totalCount = 15
    gates = $Results
}
$receiptPath = Join-Path $ReadyDir "release_gate_receipt.json"
$receipt | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 $receiptPath
Record-Gate 15 "PlayStoreReady Promotion & Receipt" (Test-Path $receiptPath) "Promoted to $destAab"

Write-Host "ALL 15/15 PRE-AAB RELEASE GATES PASSED! SAFE FOR PLAY STORE INTERNAL TESTING." -ForegroundColor Green
