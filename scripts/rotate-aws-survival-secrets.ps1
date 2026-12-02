<#
.SYNOPSIS
  Zero-Data-Loss Live AWS Secret Rotation & EC2 Hardening Script (ESS Survival Stack).
  1. Takes a verified gzip-tested pre-rotation PostgreSQL backup to S3.
  2. Generates 8 fresh CSPRNG secrets in memory and stores ADMIN_SUPER_PASSWORD securely in AWS SSM Parameter Store (SecureString).
  3. Rotates Postgres password (ALTER USER), Redis password, JWT/Internal keys, updates Caddyfile (:80 -> HTTPS 301),
     adds Docker json-file log rotation, updates backup-db.sh with gzip -t check, and restarts containers cleanly.
  4. Preserves all existing OAuth credentials (GOOGLE_*, SNAPCHAT_*, FACEBOOK_*) already stored in /opt/ess/.env.
  ZERO plaintext secrets are ever printed to stdout or committed to Git.
#>
param(
  [string]$AwsProfile = "ess-prod",
  [string]$Region = "ap-southeast-2",
  [string]$InstanceId = ""
)

$ErrorActionPreference = "Stop"
$env:Path = "C:\tools\terraform;C:\tools\aws-cli\Amazon\AWSCLIV2;$env:Path"

function New-RandomSecret([int]$Length, [string]$Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789") {
  $bytes = New-Object byte[] $Length
  $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
  try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
  $chars = for ($i = 0; $i -lt $Length; $i++) { $Alphabet[$bytes[$i] % $Alphabet.Length] }
  return -join $chars
}

Write-Host "==> 1. Exporting short-lived STS credentials ($AwsProfile / $Region)..." -ForegroundColor Cyan
$creds = aws configure export-credentials --profile $AwsProfile --format process | ConvertFrom-Json
$env:AWS_ACCESS_KEY_ID     = $creds.AccessKeyId
$env:AWS_SECRET_ACCESS_KEY = $creds.SecretAccessKey
$env:AWS_SESSION_TOKEN     = $creds.SessionToken
$env:AWS_REGION            = $Region

if (-not $InstanceId) {
  $InstanceId = (aws ec2 describe-instances --region $Region --filters "Name=tag:Tier,Values=ultra-lean-survival" "Name=instance-state-name,Values=running" --query "Reservations[0].Instances[0].InstanceId" --output text).Trim()
}
if (-not $InstanceId -or $InstanceId -eq "None") {
  Write-Error "Could not locate running survival EC2 instance in $Region."
}
Write-Host "    Target EC2 Instance: $InstanceId" -ForegroundColor Green

Write-Host "==> 2. Generating 8 fresh CSPRNG production secrets & archiving founder admin password in SSM SecureString..." -ForegroundColor Cyan
$newPgPass       = New-RandomSecret 28
$newRedisPass    = New-RandomSecret 28
$newJwtAccess    = New-RandomSecret 48
$newJwtRefresh   = New-RandomSecret 48
$newAdminJwt     = New-RandomSecret 48
$newCarromJwt    = New-RandomSecret 48
$newInternalKey  = New-RandomSecret 40
$newSuperAdminPw = "Ess!" + (New-RandomSecret 16 "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789@#%*_")

aws ssm put-parameter --region $Region --name "/ess/prod/founder_admin_password" --type "SecureString" --value $newSuperAdminPw --overwrite | Out-Null
Write-Host "    Founder password stored securely in SSM Parameter Store: /ess/prod/founder_admin_password (KMS SecureString)" -ForegroundColor Green

Write-Host "==> 3. Running verified pre-backup + live 8-secret rotation + Caddy/Docker hardening via AWS SSM..." -ForegroundColor Cyan

# Build remote bash script (base64-encoded so zero escaping issues; NEVER echoes secret values!)
$bashScript = @"
#!/bin/bash
set -euo pipefail

# 3a. Harden backup-db.sh with gzip integrity check & run pre-rotation backup FIRST!
cat > /opt/ess/backup-db.sh <<'BKPEOF'
#!/bin/bash
set -euo pipefail
source /opt/ess/.env
TS=`$(date -u +%Y%m%d_%H%M%S)
FILE="/opt/ess/backups/ess_pg_`${TS}.sql.gz"
docker compose -f /opt/ess/docker-compose.yml exec -T postgres pg_dump -U "`${POSTGRES_USER}" "`${POSTGRES_DB}" | gzip > "`${FILE}"
gzip -t "`${FILE}"
test -s "`${FILE}"
aws s3 cp "`${FILE}" "s3://`${BACKUP_BUCKET}/daily/ess_pg_`${TS}.sql.gz" --sse AES256 --region "`${AWS_REGION}"
rm -f "`${FILE}"
BKPEOF
chmod 700 /opt/ess/backup-db.sh

echo "[1/5] Running verified pre-rotation PostgreSQL backup to S3..."
/opt/ess/backup-db.sh

echo "[2/5] Updating PostgreSQL password in-place (zero data loss)..."
source /opt/ess/.env
docker compose -f /opt/ess/docker-compose.yml exec -T postgres psql -U "`${POSTGRES_USER}" -d "`${POSTGRES_DB}" -c "ALTER USER `${POSTGRES_USER} WITH PASSWORD '$newPgPass';" >/dev/null

echo "[3/5] Rewriting /opt/ess/.env (chmod 600) while preserving OAuth credentials..."
cp /opt/ess/.env /opt/ess/.env.pre_rotate.bak
chmod 600 /opt/ess/.env.pre_rotate.bak

python3 - <<'PYEOF'
from pathlib import Path
env_path = Path("/opt/ess/.env")
lines = env_path.read_text(encoding="utf-8").splitlines()
kv = {}
order = []
for line in lines:
    if not line.strip() or line.strip().startswith("#") or "=" not in line:
        continue
    k, v = line.split("=", 1)
    k = k.strip()
    if k not in kv:
        order.append(k)
    kv[k] = v

pg_user = kv.get("POSTGRES_USER", "ess_admin")
pg_db   = kv.get("POSTGRES_DB", "ess_platform")
updates = {
    "POSTGRES_PASSWORD": "$newPgPass",
    "REDIS_PASSWORD": "$newRedisPass",
    "DATABASE_URL": f"postgresql://{pg_user}:$newPgPass@postgres:5432/{pg_db}",
    "REDIS_URL": "redis://:$newRedisPass@redis:6379",
    "JWT_SECRET": "$newCarromJwt",
    "JWT_ACCESS_SECRET": "$newJwtAccess",
    "JWT_REFRESH_SECRET": "$newJwtRefresh",
    "ADMIN_JWT_SECRET": "$newAdminJwt",
    "ESS_INTERNAL_SERVICE_KEY": "$newInternalKey",
    "ADMIN_SUPER_PASSWORD": "$newSuperAdminPw",
    "ADMOB_SSV_ENFORCE": kv.get("ADMOB_SSV_ENFORCE", "false"),
}
for k, v in updates.items():
    if k not in kv:
        order.append(k)
    kv[k] = v

out = "\n".join(f"{k}={kv[k]}" for k in order) + "\n"
env_path.write_text(out, encoding="utf-8")
PYEOF
chmod 600 /opt/ess/.env
rm -f /opt/ess/.env.pre_rotate.bak

echo "[4/5] Hardening Caddyfile (:80 -> HTTPS 301) and docker-compose.yml (log rotation + SSV env)..."
source /opt/ess/.env
cat > /opt/ess/Caddyfile <<CADDYEOF
{
  email emperorsmartsolutions@gmail.com
}

admin.`${ROOT_DOMAIN} {
  encode zstd gzip
  handle /v1/* {
    reverse_proxy platform_core:4250
  }
  handle /health {
    reverse_proxy platform_core:4250
  }
  handle {
    reverse_proxy super_admin:3300
  }
}

api.`${ROOT_DOMAIN} {
  encode zstd gzip
  reverse_proxy platform_core:4250
}

carrom.`${ROOT_DOMAIN} {
  encode zstd gzip
  reverse_proxy carrom_api:4201
}

:80 {
  handle /health {
    reverse_proxy carrom_api:4201
  }
  handle /app-ads.txt {
    reverse_proxy carrom_api:4201
  }
  handle {
    redir https://{host}{uri} 301
  }
}
CADDYEOF

cat > /opt/ess/docker-compose.yml <<'COMPOSEEOF'
x-logging: &default-logging
  driver: "json-file"
  options:
    max-size: "10m"
    max-file: "3"

services:
  postgres:
    image: postgres:16-alpine
    restart: unless-stopped
    logging: *default-logging
    environment:
      POSTGRES_USER: `${POSTGRES_USER}
      POSTGRES_PASSWORD: `${POSTGRES_PASSWORD}
      POSTGRES_DB: `${POSTGRES_DB}
    volumes:
      - pg_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U `${POSTGRES_USER} -d `${POSTGRES_DB}"]
      interval: 10s
      timeout: 5s
      retries: 5

  redis:
    image: redis:7-alpine
    restart: unless-stopped
    logging: *default-logging
    command: ["redis-server", "--requirepass", "`${REDIS_PASSWORD}", "--maxmemory", "192mb", "--maxmemory-policy", "allkeys-lru", "--save", "60", "100"]
    volumes:
      - redis_data:/data
    healthcheck:
      test: ["CMD", "redis-cli", "-a", "`${REDIS_PASSWORD}", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5

  platform_core:
    image: `${ECR_BASE}/ess-platform-core-api:`${IMAGE_TAG}
    restart: unless-stopped
    logging: *default-logging
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
    environment:
      NODE_ENV: production
      HOST: 0.0.0.0
      PORT: 4250
      DATABASE_URL: `${DATABASE_URL}?schema=platform_core
      REDIS_URL: `${REDIS_URL}
      JWT_ACCESS_SECRET: `${JWT_ACCESS_SECRET}
      JWT_REFRESH_SECRET: `${JWT_REFRESH_SECRET}
      ADMIN_JWT_SECRET: `${ADMIN_JWT_SECRET}
      ESS_INTERNAL_SERVICE_KEY: `${ESS_INTERNAL_SERVICE_KEY}
      ADMIN_SUPER_EMAIL: `${ADMIN_SUPER_EMAIL}
      ADMIN_SUPER_PASSWORD: `${ADMIN_SUPER_PASSWORD}
      CORS_ALLOWED_ORIGINS: `${CORS_ALLOWED_ORIGINS}

  carrom_api:
    image: `${ECR_BASE}/carrom-aws-api:`${IMAGE_TAG}
    restart: unless-stopped
    logging: *default-logging
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
    environment:
      NODE_ENV: production
      HOST: 0.0.0.0
      PORT: 4201
      DATABASE_URL: `${DATABASE_URL}?schema=carrom_021
      REDIS_URL: `${REDIS_URL}
      JWT_SECRET: `${JWT_SECRET}
      ESS_INTERNAL_SERVICE_KEY: `${ESS_INTERNAL_SERVICE_KEY}
      PLATFORM_CORE_URL: `${PLATFORM_CORE_URL}
      CORS_ALLOWED_ORIGINS: `${CORS_ALLOWED_ORIGINS}
      PUBLIC_API_BASE_URL: https://carrom.`${ROOT_DOMAIN}
      ADMOB_SSV_ENFORCE: `${ADMOB_SSV_ENFORCE:-false}
      GOOGLE_CLIENT_IDS: `${GOOGLE_CLIENT_IDS:-}
      GOOGLE_OAUTH_CLIENT_ID: `${GOOGLE_OAUTH_CLIENT_ID:-}
      GOOGLE_OAUTH_CLIENT_SECRET: `${GOOGLE_OAUTH_CLIENT_SECRET:-}
      SNAPCHAT_CLIENT_ID: `${SNAPCHAT_CLIENT_ID:-}
      SNAPCHAT_CLIENT_SECRET: `${SNAPCHAT_CLIENT_SECRET:-}
      FACEBOOK_APP_ID: `${FACEBOOK_APP_ID:-}
      FACEBOOK_APP_SECRET: `${FACEBOOK_APP_SECRET:-}

  super_admin:
    image: `${ECR_BASE}/ess-super-admin:`${IMAGE_TAG}
    restart: unless-stopped
    logging: *default-logging

  caddy:
    image: caddy:2.9-alpine
    restart: unless-stopped
    logging: *default-logging
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - /opt/ess/Caddyfile:/etc/caddy/Caddyfile:ro
      - /opt/ess/caddy_data:/data
      - /opt/ess/caddy_config:/config
    depends_on:
      - super_admin
      - platform_core
      - carrom_api

volumes:
  pg_data:
  redis_data:
COMPOSEEOF

echo "[5/5] Restarting stack with rotated secrets & verifying health..."
cd /opt/ess && docker compose up -d --force-recreate redis platform_core carrom_api super_admin caddy
sleep 8
docker compose -f /opt/ess/docker-compose.yml ps
curl -fsS https://carrom.`${ROOT_DOMAIN}/health && echo ""
curl -fsS https://api.`${ROOT_DOMAIN}/health && echo ""
curl -fsS https://admin.`${ROOT_DOMAIN}/health && echo ""
echo "SECRET_ROTATION_COMPLETE=OK"
"@

$b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes(($bashScript -replace "`r`n", "`n")))
$paramsFile = Join-Path $env:TEMP ("ess_rotate_" + [guid]::NewGuid().ToString("N") + ".json")
try {
  @{
    commands = @(
      "set -euo pipefail",
      "echo '$b64' | base64 -d > /tmp/ess_rotate_run.sh",
      "chmod 700 /tmp/ess_rotate_run.sh",
      "/tmp/ess_rotate_run.sh",
      "rm -f /tmp/ess_rotate_run.sh"
    )
  } | ConvertTo-Json -Depth 4 | Set-Content -Path $paramsFile -Encoding ascii

  $cmdId = aws ssm send-command --region $Region --instance-ids $InstanceId --document-name "AWS-RunShellScript" --parameters "file://$paramsFile" --query "Command.CommandId" --output text
} finally {
  Remove-Item $paramsFile -Force -ErrorAction SilentlyContinue
}

if (-not $cmdId) { Write-Error "Failed to submit SSM secret rotation command." }
Write-Host "    SSM Command ID: $cmdId (waiting for completion...)" -ForegroundColor Cyan

for ($i = 0; $i -lt 48; $i++) {
  Start-Sleep -Seconds 5
  $inv = aws ssm get-command-invocation --region $Region --command-id $cmdId --instance-id $InstanceId --output json 2>$null | ConvertFrom-Json
  if ($inv.Status -in @("Success","Failed","TimedOut","Cancelled")) {
    Write-Host "    SSM Status: $($inv.Status)" -ForegroundColor Green
    Write-Output $inv.StandardOutputContent
    if ($inv.StandardErrorContent) { Write-Output "STDERR:`n$($inv.StandardErrorContent)" }
    if ($inv.Status -ne "Success") { Write-Error "Remote secret rotation failed ($($inv.Status))" }
    break
  }
}
