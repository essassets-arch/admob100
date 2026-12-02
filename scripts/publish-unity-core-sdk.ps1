param(
    [Parameter(Mandatory = $false)]
    [string]$RemoteUrl = "",
    [Parameter(Mandatory = $false)]
    [string]$VersionTag = "v1.1.0"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$PkgSrc = Join-Path $RepoRoot "unity\packages\com.emperorsmartsolutions.core"
$StageDir = Join-Path $env:TEMP "ess-unity-core-sdk-stage"

if (-not (Test-Path (Join-Path $PkgSrc "package.json"))) {
    throw "Could not find com.emperorsmartsolutions.core at $PkgSrc"
}

if (Test-Path $StageDir) { Remove-Item -Recurse -Force $StageDir }
New-Item -ItemType Directory -Force -Path $StageDir | Out-Null

# Copy clean UPM package contents into isolated Git staging directory
Copy-Item -Path (Join-Path $PkgSrc "*") -Destination $StageDir -Recurse -Force
Copy-Item -Path (Join-Path $RepoRoot "docs\ESS_EXTERNAL_GAME_SDK_GUIDE.md") -Destination (Join-Path $StageDir "README.md") -Force

Push-Location $StageDir
try {
    git init -b main | Out-Null
    git add -A
    git commit -m "chore(sdk): publish com.emperorsmartsolutions.core $VersionTag" | Out-Null
    git tag -a $VersionTag -m "ESS Unity Core SDK $VersionTag"

    if (-not [string]::IsNullOrWhiteSpace($RemoteUrl)) {
        git remote add origin $RemoteUrl
        git push -u origin main --force
        git push origin $VersionTag --force
        Write-Host ""
        Write-Host "PUBLISHED ESS Unity Core SDK $VersionTag to $RemoteUrl" -ForegroundColor Green
        Write-Host "External game repos can install via Packages/manifest.json:" -ForegroundColor Cyan
        Write-Host "  `"com.emperorsmartsolutions.core`": `"$RemoteUrl#$VersionTag`""
    }
    else {
        Write-Host ""
        Write-Host "Staged clean UPM SDK repository locally at: $StageDir (tag $VersionTag)" -ForegroundColor Yellow
        Write-Host "Pass -RemoteUrl https://github.com/<org>/ess-unity-core-sdk.git -VersionTag $VersionTag to push live."
    }
}
finally {
    Pop-Location
}
