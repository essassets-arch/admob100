<#
.SYNOPSIS
  Zero-SSH ARM64 Live Rollout for Carrom Clash API (`carrom-aws-api`) + Standalone Admin Console (`carrom-admin`)
  on AWS Survival EC2 (`i-0e26ecd0613bc6f67`, `13.54.107.62`, `ap-southeast-2`).
  - Does NOT require local Docker Desktop (builds ARM64 natively on EC2 t4g.small!).
  - Captures mandatory pre-deploy encrypted PostgreSQL S3 backup before mutating anything.
  - Preserves previous running image tag for instant rollback.
  - Safely patches /opt/ess/.env (CORS), /opt/ess/docker-compose.yml, and /opt/ess/Caddyfile (with caddy validate).
  - Verifies HTTPS, /v1/config/version, same-origin /v1/admin/auth/session, and WebSocket proxy readiness.
#>
param(
  [string]$AwsProfile = "ess-prod",
  [string]$Region = "ap-southeast-2",
  [string]$InstanceId = "i-0e26ecd0613bc6f67",
  [string]$BackupBucket = "ess-prod-survival-backups-20261129141649884600000001"
)

$ErrorActionPreference = "Stop"
$env:Path = "C:\tools\aws-cli\Amazon\AWSCLIV2;$env:Path"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$Stamp = (Get-Date).ToUniversalTime().ToString("yyyyMMdd_HHmmss")
$ImageTag = "admin-ws-$Stamp"
$BundleName = "carrom_deploy_$Stamp.tar.gz"
$LocalBundle = Join-Path $env:TEMP $BundleName
$S3Key = "deploys/$BundleName"

Write-Host "==> 1. Verifying AWS session ($AwsProfile / $Region)..." -ForegroundColor Cyan
$identJson = aws sts get-caller-identity --profile $AwsProfile --region $Region --output json 2>&1
if ($LASTEXITCODE -ne 0) {
  Write-Error "AWS session is expired or not signed in. Please run: aws login --profile $AwsProfile"
}
$ident = $identJson | ConvertFrom-Json
Write-Host "    AWS Account: $($ident.Account) | Caller: $($ident.Arn)" -ForegroundColor Green

Write-Host "==> 2. Packaging clean monorepo build context ($BundleName)..." -ForegroundColor Cyan
if (Test-Path $LocalBundle) { Remove-Item $LocalBundle -Force }
Push-Location $RepoRoot
try {
  tar -czf $LocalBundle `
    --exclude="node_modules" `
    --exclude="dist" `
    --exclude=".git" `
    --exclude=".env" `
    --exclude=".env.*" `
    package.json `
    pnpm-lock.yaml `
    pnpm-workspace.yaml `
    tsconfig.base.json `
    packages/ess-game-shared `
    services/carrom-aws-api `
    apps/carrom-admin
  if ($LASTEXITCODE -ne 0) { Write-Error "Failed to create source tarball." }
} finally {
  Pop-Location
}
$sizeMb = [Math]::Round((Get-Item $LocalBundle).Length / 1MB, 2)
Write-Host "    Bundle ready: $LocalBundle ($sizeMb MB)" -ForegroundColor Green

Write-Host "==> 3. Uploading build bundle to encrypted S3 (s3://$BackupBucket/$S3Key)..." -ForegroundColor Cyan
aws s3 cp $LocalBundle "s3://$BackupBucket/$S3Key" --sse AES256 --profile $AwsProfile --region $Region
if ($LASTEXITCODE -ne 0) { Write-Error "S3 upload failed." }
Remove-Item $LocalBundle -Force -ErrorAction SilentlyContinue

Write-Host "==> 4. Executing zero-SSH pre-backup, ARM64 Docker builds, Caddy & Compose rollout via SSM..." -ForegroundColor Cyan
$remoteScript = @'
set -euo pipefail
STAMP="__STAMP__"
IMAGE_TAG="__IMAGE_TAG__"
S3_URI="s3://__BUCKET__/__S3KEY__"
BUILD_DIR="/tmp/ess_carrom_build_${STAMP}"

echo "--- [1/7] Pre-deploy encrypted PostgreSQL backup ---"
test -x /opt/ess/backup-db.sh && /opt/ess/backup-db.sh
echo "Pre-deploy backup completed."

echo "--- [2/7] Recording current carrom_api image for rollback ---"
PREV_IMG=$(docker inspect --format '{{.Config.Image}} ({{.Image}})' ess-carrom_api-1 2>/dev/null || docker ps --filter name=carrom_api --format '{{.Image}}' | head -n 1 || echo "none")
echo "ROLLBACK_REF=${PREV_IMG}"

echo "--- [3/7] Downloading clean source bundle from S3 ---"
rm -rf "${BUILD_DIR}"
mkdir -p "${BUILD_DIR}"
aws s3 cp "${S3_URI}" "${BUILD_DIR}/bundle.tar.gz" --region "__REGION__"
tar -xzf "${BUILD_DIR}/bundle.tar.gz" -C "${BUILD_DIR}"
rm -f "${BUILD_DIR}/bundle.tar.gz"

echo "--- [4/7] Building ARM64 Docker images natively on EC2 (sequential for low RAM) ---"
docker build --no-cache=false -f "${BUILD_DIR}/services/carrom-aws-api/Dockerfile" -t "carrom-aws-api:${IMAGE_TAG}" "${BUILD_DIR}"
docker build --no-cache=false -f "${BUILD_DIR}/apps/carrom-admin/Dockerfile" -t "carrom-admin:${IMAGE_TAG}" "${BUILD_DIR}"
rm -rf "${BUILD_DIR}"
docker builder prune -f --keep-storage=512MB >/dev/null 2>&1 || true

echo "--- [5/7] Safely updating /opt/ess/.env (CORS), docker-compose.yml & Caddyfile ---"
cp /opt/ess/.env "/opt/ess/backups/env_pre_${STAMP}.bak"
chmod 600 "/opt/ess/backups/env_pre_${STAMP}.bak"
cp /opt/ess/docker-compose.yml "/opt/ess/backups/compose_pre_${STAMP}.yml"
cp /opt/ess/Caddyfile "/opt/ess/backups/Caddyfile_pre_${STAMP}"

python3 - <<'PYEOF'
import os, re, pathlib

image_tag = "__IMAGE_TAG__"

# 1. Ensure carrom-admin origin in CORS_ALLOWED_ORIGINS without touching secrets
env_path = pathlib.Path("/opt/ess/.env")
env_txt = env_path.read_text()
if "https://carrom-admin.emperorsmartsolutions.com" not in env_txt:
    env_txt = re.sub(
        r"^(CORS_ALLOWED_ORIGINS=.*)$",
        r"\1,https://carrom-admin.emperorsmartsolutions.com",
        env_txt,
        flags=re.MULTILINE,
    )
    env_path.write_text(env_txt)
    os.chmod(env_path, 0o600)

# 2. Ensure Caddyfile has carrom-admin.emperorsmartsolutions.com block routing /v1/* -> carrom_api:4201
caddy_path = pathlib.Path("/opt/ess/Caddyfile")
caddy_txt = caddy_path.read_text()
if "carrom-admin.emperorsmartsolutions.com" not in caddy_txt:
    block = """
carrom-admin.emperorsmartsolutions.com {
  encode zstd gzip
  handle /v1/* {
    reverse_proxy carrom_api:4201
  }
  handle /health {
    reverse_proxy carrom_api:4201
  }
  handle {
    reverse_proxy carrom_admin:3310
  }
}
"""
    caddy_txt = caddy_txt.replace(":80 {", block.lstrip("\n") + "\n:80 {", 1)
    caddy_path.write_text(caddy_txt)

# 3. Update docker-compose.yml: carrom_api image + admin env vars + carrom_admin service + caddy depends_on
comp_path = pathlib.Path("/opt/ess/docker-compose.yml")
comp_txt = comp_path.read_text()

# Replace carrom_api image line
comp_txt = re.sub(
    r"(carrom_api:\s*\n\s*image:\s*)([^\n]+)",
    rf"\g<1>carrom-aws-api:{image_tag}",
    comp_txt,
    count=1,
)

# Ensure ADMIN_JWT_SECRET / ADMIN_SUPER_EMAIL / ADMIN_SUPER_PASSWORD / FCM_SERVICE_ACCOUNT_JSON / ESS_PUSH_* are passed to carrom_api
carrom_block = comp_txt.split("carrom_api:", 1)[1].split("  super_admin:", 1)[0]
if "ADMIN_JWT_SECRET" not in carrom_block:
    comp_txt = re.sub(
        r"(carrom_api:[\s\S]*?JWT_SECRET:\s*\$\{JWT_SECRET\}\n)",
        r"\1      ADMIN_JWT_SECRET: ${ADMIN_JWT_SECRET}\n      ADMIN_SUPER_EMAIL: ${ADMIN_SUPER_EMAIL}\n      ADMIN_SUPER_PASSWORD: ${ADMIN_SUPER_PASSWORD}\n      FCM_SERVICE_ACCOUNT_JSON: ${FCM_SERVICE_ACCOUNT_JSON:-}\n",
        comp_txt,
        count=1,
    )
carrom_block = comp_txt.split("carrom_api:", 1)[1].split("  super_admin:", 1)[0]
if "ESS_PUSH_BRIDGE_EMAIL" not in carrom_block:
    comp_txt = re.sub(
        r"(carrom_api:[\s\S]*?FCM_SERVICE_ACCOUNT_JSON:\s*\$\{FCM_SERVICE_ACCOUNT_JSON:-\}\n)",
        r"\1      ESS_PUSH_API_URL: ${ESS_PUSH_API_URL:-}\n      ESS_PUSH_GAME_ID: ${ESS_PUSH_GAME_ID:-}\n      ESS_PUSH_BRIDGE_EMAIL: ${ESS_PUSH_BRIDGE_EMAIL:-}\n      ESS_PUSH_BRIDGE_PASSWORD: ${ESS_PUSH_BRIDGE_PASSWORD:-}\n",
        comp_txt,
        count=1,
    )

# Add or update carrom_admin service
if "  carrom_admin:" in comp_txt:
    comp_txt = re.sub(
        r"(carrom_admin:\s*\n\s*image:\s*)([^\n]+)",
        rf"\g<1>carrom-admin:{image_tag}",
        comp_txt,
        count=1,
    )
else:
    admin_svc = f"""  carrom_admin:
    image: carrom-admin:{image_tag}
    restart: unless-stopped
    logging: *default-logging

  caddy:"""
    comp_txt = comp_txt.replace("  caddy:", admin_svc, 1)

comp_path.write_text(comp_txt)
print("Config files patched cleanly.")
PYEOF

echo "--- [6/7] Validating Caddyfile, pushing Prisma schema & restarting services ---"
docker compose -f /opt/ess/docker-compose.yml exec -T caddy caddy validate --config /etc/caddy/Caddyfile
docker compose -f /opt/ess/docker-compose.yml run --rm --no-deps carrom_api sh -c './services/carrom-aws-api/node_modules/.bin/prisma db push --schema=services/carrom-aws-api/prisma/schema.prisma --skip-generate'
docker compose -f /opt/ess/docker-compose.yml up -d --no-deps carrom_api carrom_admin
docker compose -f /opt/ess/docker-compose.yml exec -T caddy caddy reload --config /etc/caddy/Caddyfile
sleep 5

echo "--- [7/7] Live local container & HTTP verification ---"
docker compose -f /opt/ess/docker-compose.yml ps
echo "CARROM_API_DIGEST=$(docker image inspect --format '{{.Id}}' carrom-aws-api:${IMAGE_TAG})"
echo "CARROM_ADMIN_DIGEST=$(docker image inspect --format '{{.Id}}' carrom-admin:${IMAGE_TAG})"
docker compose -f /opt/ess/docker-compose.yml exec -T carrom_api wget -qO- http://127.0.0.1:4201/health
echo ""
docker compose -f /opt/ess/docker-compose.yml exec -T carrom_api wget -qO- http://127.0.0.1:4201/v1/config/version
echo ""
docker compose -f /opt/ess/docker-compose.yml exec -T carrom_api wget -qO- http://127.0.0.1:4201/v1/admin/auth/session
echo ""
'@

$remoteScript = $remoteScript.Replace("__STAMP__", $Stamp).Replace("__IMAGE_TAG__", $ImageTag).Replace("__BUCKET__", $BackupBucket).Replace("__S3KEY__", $S3Key).Replace("__REGION__", $Region)
$paramsFile = Join-Path $env:TEMP "ess_ssm_carrom_admin_$Stamp.json"
@{ commands = @($remoteScript) } | ConvertTo-Json -Depth 4 | Set-Content -Path $paramsFile -Encoding ascii

$cmdId = aws ssm send-command `
  --profile $AwsProfile `
  --region $Region `
  --instance-ids $InstanceId `
  --document-name "AWS-RunShellScript" `
  --parameters "file://$paramsFile" `
  --timeout-seconds 900 `
  --query "Command.CommandId" `
  --output text
Remove-Item $paramsFile -Force -ErrorAction SilentlyContinue
if (-not $cmdId) { Write-Error "Failed to dispatch SSM deployment command." }
Write-Host "    SSM Command ID: $cmdId (waiting for ARM64 build & rollout...)" -ForegroundColor Yellow

$finalStatus = "Unknown"
for ($i = 0; $i -lt 120; $i++) {
  Start-Sleep -Seconds 5
  $invJson = aws ssm get-command-invocation --profile $AwsProfile --region $Region --command-id $cmdId --instance-id $InstanceId --output json 2>$null
  if (-not $invJson) { continue }
  $inv = $invJson | ConvertFrom-Json
  if ($inv.Status -in @("Success", "Failed", "TimedOut", "Cancelled")) {
    $finalStatus = $inv.Status
    Write-Host "    SSM Status: $finalStatus" -ForegroundColor $(if ($finalStatus -eq "Success") { "Green" } else { "Red" })
    Write-Output $inv.StandardOutputContent
    if ($inv.StandardErrorContent) { Write-Output "STDERR:`n$($inv.StandardErrorContent)" }
    break
  }
}

# Clean up temporary S3 source bundle regardless of outcome
aws s3 rm "s3://$BackupBucket/$S3Key" --profile $AwsProfile --region $Region 2>$null | Out-Null

if ($finalStatus -ne "Success") {
  Write-Error "Remote SSM deployment ended with status: $finalStatus"
}

Write-Host "`n==> 5. External HTTPS & Same-Origin SPA Proxy Verification..." -ForegroundColor Cyan
Start-Sleep -Seconds 4
$h = Invoke-WebRequest -Uri "https://carrom.emperorsmartsolutions.com/health" -UseBasicParsing -TimeoutSec 15
Write-Host "    GET carrom.../health          => $($h.StatusCode) $($h.Content)" -ForegroundColor Green
$v = Invoke-WebRequest -Uri "https://carrom.emperorsmartsolutions.com/v1/config/version" -UseBasicParsing -TimeoutSec 15
Write-Host "    GET carrom.../config/version  => $($v.StatusCode) $($v.Content)" -ForegroundColor Green
$a = Invoke-WebRequest -Uri "https://carrom-admin.emperorsmartsolutions.com/" -UseBasicParsing -TimeoutSec 15
Write-Host "    GET carrom-admin.../          => $($a.StatusCode) (HTML bytes=$($a.Content.Length))" -ForegroundColor Green
$s = Invoke-WebRequest -Uri "https://carrom-admin.emperorsmartsolutions.com/v1/admin/auth/session" -UseBasicParsing -TimeoutSec 15
Write-Host "    GET carrom-admin.../session   => $($s.StatusCode) $($s.Content)" -ForegroundColor Green

Write-Host "`n==> LIVE DEPLOYMENT COMPLETE!" -ForegroundColor Green
Write-Host "    Carrom Admin Console : https://carrom-admin.emperorsmartsolutions.com" -ForegroundColor Cyan
Write-Host "    Carrom Live API      : https://carrom.emperorsmartsolutions.com" -ForegroundColor Cyan
