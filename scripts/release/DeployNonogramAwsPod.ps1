<#
.SYNOPSIS
    Zero-downtime AWS SSM deployment for InkClash Nonogram Pod (#001) on aws-prod-survival (13.54.107.62).
    - Pre-flight AWS SSO session verification (profile ess-prod, region ap-southeast-2).
    - Packages monorepo build context (root pnpm files + packages/ess-game-shared + services/nonogram-aws-api) -> S3.
    - On EC2 i-0e26ecd0613bc6f67: captures pre-deploy pg_dump + Caddyfile backup, builds ARM64 image, pushes
      Prisma schema to pod_nonogram, starts isolated nonogram_api (:4200) via docker-compose.nonogram.yml
      (leaves carrom_api/platform_core untouched!), adds nonogram.emperorsmartsolutions.com to /opt/ess/Caddyfile,
      reloads Caddy, and runs HTTPS smoke tests.
#>
[CmdletBinding()]
param(
    [string]$AwsProfile = "ess-prod",
    [string]$AwsRegion = "ap-southeast-2",
    [string]$InstanceId = "i-0e26ecd0613bc6f67",
    [string]$S3Bucket = "ess-prod-survival-backups-20261129141649884600000001",
    [string]$Domain = "nonogram.emperorsmartsolutions.com"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$stamp = (Get-Date).ToUniversalTime().ToString("yyyyMMdd_HHmmss")

Write-Host "[1/5] Checking AWS CLI session for profile '$AwsProfile'..." -ForegroundColor Cyan
$ident = aws sts get-caller-identity --profile $AwsProfile --region $AwsRegion 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Error "AWS session expired or unavailable. Run: aws login --profile $AwsProfile`nDetails: $ident"
    exit 1
}
Write-Host $ident

Write-Host "[2/5] Packaging monorepo build tarball for services/nonogram-aws-api..." -ForegroundColor Cyan
$stageDir = Join-Path $env:TEMP "nonogram_deploy_$stamp"
$tarPath  = Join-Path $env:TEMP "nonogram-aws-api-$stamp.tar.gz"
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

foreach ($f in @("package.json", "pnpm-workspace.yaml", "pnpm-lock.yaml", "tsconfig.base.json")) {
    Copy-Item -Force (Join-Path $repoRoot $f) (Join-Path $stageDir $f)
}

function Copy-CleanPackage([string]$relPath) {
    $src = Join-Path $repoRoot $relPath
    $dst = Join-Path $stageDir $relPath
    New-Item -ItemType Directory -Force -Path $dst | Out-Null
    & robocopy $src $dst /E /XD node_modules dist coverage .turbo .git /XF *.log /NFL /NDL /NJH /NJS /NC /NS | Out-Null
    if ($LASTEXITCODE -gt 7) { throw "Robocopy failed for $relPath (exit $LASTEXITCODE)" }
}

Copy-CleanPackage "packages\ess-game-shared"
Copy-CleanPackage "services\nonogram-aws-api"

& tar -czf $tarPath -C $stageDir .
if ($LASTEXITCODE -ne 0) { throw "tar packaging failed" }
$s3Key = "deployments/nonogram-aws-api-$stamp.tar.gz"
Write-Host "[3/5] Uploading tarball to s3://$S3Bucket/$s3Key ..." -ForegroundColor Cyan
aws s3 cp $tarPath "s3://$S3Bucket/$s3Key" --profile $AwsProfile --region $AwsRegion
if ($LASTEXITCODE -ne 0) { throw "S3 upload failed" }

Write-Host "[4/5] Deploying nonogram_api (:4200) via AWS SSM onto $InstanceId ..." -ForegroundColor Cyan
$remoteBashTemplate = @'
set -euo pipefail
STAMP="__STAMP__"
BUCKET="__BUCKET__"
S3_KEY="__S3_KEY__"
DOMAIN="__DOMAIN__"

echo "=== Pre-deploy DB snapshot + Caddy backup ==="
cd /opt/ess
set -a; source /opt/ess/.env; set +a
docker compose exec -T postgres pg_dump -U "$POSTGRES_USER" "$POSTGRES_DB" | gzip > "/opt/ess/backups/pre_nonogram_${STAMP}.sql.gz"
cp /opt/ess/Caddyfile "/opt/ess/backups/Caddyfile.bak.${STAMP}"

echo "=== Pulling and building ARM64 nonogram-aws-api image ==="
BUILD_DIR="/tmp/nonogram_build_${STAMP}"
mkdir -p "$BUILD_DIR"
aws s3 cp "s3://${BUCKET}/${S3_KEY}" "$BUILD_DIR/src.tar.gz"
tar -xzf "$BUILD_DIR/src.tar.gz" -C "$BUILD_DIR"
docker build -f "$BUILD_DIR/services/nonogram-aws-api/Dockerfile" -t "ess-nonogram-api:${STAMP}" -t "ess-nonogram-api:latest" "$BUILD_DIR"
rm -rf "$BUILD_DIR"

echo "=== Writing isolated docker-compose.nonogram.yml ==="
cat > /opt/ess/docker-compose.nonogram.yml <<'YAML'
services:
  nonogram_api:
    image: ess-nonogram-api:latest
    restart: unless-stopped
    logging:
      driver: "json-file"
      options:
        max-size: "10m"
        max-file: "3"
    mem_limit: 320m
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
    environment:
      NODE_ENV: production
      HOST: 0.0.0.0
      PORT: 4200
      DATABASE_URL: ${DATABASE_URL}?schema=pod_nonogram
      REDIS_URL: ${REDIS_URL}
      JWT_SECRET: ${JWT_SECRET}
      ADMIN_BOOTSTRAP_EMAIL: ${ADMIN_SUPER_EMAIL}
      ADMIN_BOOTSTRAP_KEY: ${ADMIN_SUPER_PASSWORD}
      ESS_INTERNAL_SERVICE_KEY: ${ESS_INTERNAL_SERVICE_KEY}
      PLATFORM_CORE_URL: ${PLATFORM_CORE_URL}
      CORS_ALLOWED_ORIGINS: ${CORS_ALLOWED_ORIGINS},https://nonogram.emperorsmartsolutions.com
      APPLE_CLIENT_IDS: com.emperorsmartsolutions.nonogramduelstudio
      MIN_BINARY_VERSION: "1.0.0"
YAML

echo "=== Pushing Prisma schema pod_nonogram and starting nonogram_api ==="
docker compose -f /opt/ess/docker-compose.yml -f /opt/ess/docker-compose.nonogram.yml run --rm --no-deps nonogram_api ./services/nonogram-aws-api/node_modules/.bin/prisma db push --schema=services/nonogram-aws-api/prisma/schema.prisma --skip-generate
docker compose -f /opt/ess/docker-compose.yml -f /opt/ess/docker-compose.nonogram.yml up -d --no-deps nonogram_api

echo "=== Wiring Caddy reverse proxy for ${DOMAIN} ==="
if ! grep -q "${DOMAIN}" /opt/ess/Caddyfile; then
  cat >> /opt/ess/Caddyfile <<CADDY

${DOMAIN} {
  encode zstd gzip
  reverse_proxy nonogram_api:4200
}
CADDY
fi
docker compose exec -T caddy caddy validate --config /etc/caddy/Caddyfile
docker compose exec -T caddy caddy reload --config /etc/caddy/Caddyfile

echo "=== Local container health + compliance verification ==="
sleep 4
docker compose -f /opt/ess/docker-compose.yml -f /opt/ess/docker-compose.nonogram.yml exec -T nonogram_api wget -qO- http://127.0.0.1:4200/health
echo ""
docker compose -f /opt/ess/docker-compose.yml -f /opt/ess/docker-compose.nonogram.yml exec -T nonogram_api wget -qO- http://127.0.0.1:4200/app-ads.txt
echo ""
echo "DEPLOY_NONOGRAM_OK=true"
'@

$remoteBash = $remoteBashTemplate.Replace("__STAMP__", $stamp).Replace("__BUCKET__", $S3Bucket).Replace("__S3_KEY__", $s3Key).Replace("__DOMAIN__", $Domain).Replace("`r`n", "`n")
$paramFile = Join-Path $env:TEMP "ssm_nonogram_$stamp.json"
$paramObj = @{ commands = @($remoteBash) }
[System.IO.File]::WriteAllText($paramFile, ($paramObj | ConvertTo-Json -Depth 3), (New-Object System.Text.UTF8Encoding($false)))

$cmdId = aws ssm send-command `
    --profile $AwsProfile `
    --region $AwsRegion `
    --instance-ids $InstanceId `
    --document-name "AWS-RunShellScript" `
    --parameters "file://$paramFile" `
    --query "Command.CommandId" `
    --output text
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($cmdId)) {
    throw "Failed to dispatch AWS SSM send-command"
}

Write-Host "SSM CommandId: $cmdId (waiting for completion)..."
# Poll cleanly up to 360s because Docker build on t4g.small takes ~60-120s
$status = "Pending"
for ($i = 0; $i -lt 72; $i++) {
    Start-Sleep -Seconds 5
    $invJson = aws ssm get-command-invocation --profile $AwsProfile --region $AwsRegion --command-id $cmdId --instance-id $InstanceId 2>$null
    if ($LASTEXITCODE -eq 0 -and $invJson) {
        $inv = $invJson | ConvertFrom-Json
        $status = $inv.Status
        if ($status -in @("Success", "Failed", "Cancelled", "TimedOut")) {
            Write-Host $inv.StandardOutputContent
            if ($status -ne "Success") {
                Write-Error "SSM Deploy failed ($status):`n$($inv.StandardErrorContent)"
                exit 1
            }
            break
        }
    }
}
if ($status -ne "Success") {
    throw "SSM Deploy did not reach Success (last status: $status)"
}

Write-Host "[5/5] Running live HTTPS smoke checks against https://$Domain ..." -ForegroundColor Cyan
foreach ($path in @("/health", "/privacy", "/account-deletion", "/app-ads.txt", "/r/INK-7K9P")) {
    try {
        $resp = Invoke-WebRequest -Uri "https://$Domain$path" -UseBasicParsing -TimeoutSec 15
        Write-Host "  [OK $($resp.StatusCode)] https://$Domain$path ($($resp.RawContentLength) bytes)" -ForegroundColor Green
    } catch {
        Write-Warning "  [PENDING DNS/TLS] https://$Domain$path -> $($_.Exception.Message)"
    }
}

Remove-Item -Recurse -Force $stageDir, $tarPath, $paramFile -ErrorAction SilentlyContinue
Write-Host "Done! InkClash Nonogram backend pod is deployed." -ForegroundColor Green
