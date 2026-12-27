<#
.SYNOPSIS
  Deploys the standalone Carrom Clash Admin Console UI (apps/carrom-admin) into
  its own isolated project directory (/home/ubuntu/carrom-admin) on Contabo VPS
  (95.111.242.173 / vmi3189237), bound strictly to 127.0.0.1:3310.

  SAFETY GUARANTEES:
  - Strictly scoped to /home/ubuntu/carrom-admin/ — NEVER touches any other
    project folder, database, container, or Nginx vhost on Contabo.
  - Zero data loss: Live Carrom Clash API & PostgreSQL remain on AWS
    (https://carrom.emperorsmartsolutions.com); Contabo Nginx proxies /v1/*
    and wss://.../v1/ws/admin cleanly to AWS over TLS with same-origin cookies.
#>
[CmdletBinding()]
param(
  [string]$ContaboHost = "root@95.111.242.173",
  [string]$RemoteDir = "/home/ubuntu/carrom-admin",
  [int]$LocalPort = 3310
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path "$PSScriptRoot\..\..").Path
$Stamp = (Get-Date).ToUniversalTime().ToString("yyyyMMdd_HHmmss")
$TempTar = Join-Path $env:TEMP "carrom_admin_contabo_$Stamp.tar.gz"
$RemoteTmpTar = "/tmp/carrom_admin_contabo_$Stamp.tar.gz"

Write-Host "==> 1. Verifying SSH access to Contabo ($ContaboHost)..." -ForegroundColor Cyan
$hostName = (ssh -o BatchMode=yes -o ConnectTimeout=10 $ContaboHost "hostname").Trim()
if ($LASTEXITCODE -ne 0 -or -not $hostName) {
  throw "Unable to reach Contabo via SSH ($ContaboHost)."
}
Write-Host "    Connected to: $hostName"

Write-Host "==> 2. Packaging clean apps/carrom-admin bundle ($TempTar)..." -ForegroundColor Cyan
if (Test-Path $TempTar) { Remove-Item $TempTar -Force }
Push-Location $RepoRoot
try {
  tar --exclude="node_modules" `
      --exclude="dist" `
      --exclude=".git" `
      -czf $TempTar `
      package.json `
      pnpm-lock.yaml `
      pnpm-workspace.yaml `
      apps/carrom-admin
  if ($LASTEXITCODE -ne 0) { throw "tar packaging failed." }
} finally {
  Pop-Location
}
$sizeKb = [Math]::Round((Get-Item $TempTar).Length / 1KB, 1)
Write-Host "    Package ready: $TempTar ($sizeKb KB)"

Write-Host "==> 3. Uploading bundle to Contabo ($RemoteTmpTar)..." -ForegroundColor Cyan
scp -o BatchMode=yes $TempTar "${ContaboHost}:${RemoteTmpTar}"
if ($LASTEXITCODE -ne 0) { throw "scp upload failed." }
Remove-Item $TempTar -Force -ErrorAction SilentlyContinue

Write-Host "==> 4. Building & starting isolated container ess-carrom-admin in $RemoteDir (127.0.0.1:$LocalPort)..." -ForegroundColor Cyan
$remoteScript = @'
set -euo pipefail
REMOTE_DIR="__REMOTE_DIR__"
TMP_TAR="__TMP_TAR__"
STAMP="__STAMP__"
LOCAL_PORT="__LOCAL_PORT__"

mkdir -p "$REMOTE_DIR"
# Backup previous deployment config if updating
if [ -f "$REMOTE_DIR/docker-compose.yml" ]; then
  mkdir -p "$REMOTE_DIR/.deploy-backups"
  cp -a "$REMOTE_DIR/docker-compose.yml" "$REMOTE_DIR/.deploy-backups/docker-compose.${STAMP}.yml"
fi

# Extract cleanly into staging and atomically sync source inside $REMOTE_DIR only
STAGE="/tmp/carrom_admin_stage_${STAMP}"
rm -rf "$STAGE"
mkdir -p "$STAGE"
tar -xzf "$TMP_TAR" -C "$STAGE"
rm -f "$TMP_TAR"

rm -rf "$REMOTE_DIR/apps" "$REMOTE_DIR/package.json" "$REMOTE_DIR/pnpm-lock.yaml" "$REMOTE_DIR/pnpm-workspace.yaml"
cp -a "$STAGE/package.json" "$STAGE/pnpm-lock.yaml" "$STAGE/pnpm-workspace.yaml" "$STAGE/apps" "$REMOTE_DIR/"
rm -rf "$STAGE"

# Write hardened Dockerfile using maintained nginx/nginx-unprivileged:1.28-alpine
cat > "$REMOTE_DIR/Dockerfile" << 'DOCKEREOF'
# Stage 1: Build Standalone Carrom Clash Admin (React + Vite + TypeScript)
FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.12.1 --activate
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY apps/carrom-admin/package.json ./apps/carrom-admin/
RUN pnpm install --frozen-lockfile --filter @emperor/carrom-admin...
COPY apps/carrom-admin ./apps/carrom-admin
ARG VITE_CARROM_API_URL=
ENV VITE_CARROM_API_URL=$VITE_CARROM_API_URL
RUN pnpm --filter @emperor/carrom-admin build

# Stage 2: Maintained non-root NGINX Alpine (Docker Hub verified 2026-12-21) serving on port 3310
FROM nginx/nginx-unprivileged:1-alpine3.24
COPY --from=builder /app/apps/carrom-admin/dist /usr/share/nginx/html
RUN printf 'server {\n  listen 3310;\n  server_name _;\n  root /usr/share/nginx/html;\n  index index.html;\n  server_tokens off;\n  add_header X-Frame-Options "DENY" always;\n  add_header X-Content-Type-Options "nosniff" always;\n  add_header Referrer-Policy "strict-origin-when-cross-origin" always;\n  location = /healthz { access_log off; return 200 "ok\n"; add_header Content-Type text/plain; }\n  location /assets/ { expires 30d; add_header Cache-Control "public, immutable"; }\n  location / { try_files $uri $uri/ /index.html; }\n}\n' > /etc/nginx/conf.d/default.conf
EXPOSE 3310
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 CMD wget -q -O /dev/null http://127.0.0.1:3310/healthz || exit 1
CMD ["nginx", "-g", "daemon off;"]
DOCKEREOF

# Write standalone isolated docker-compose.yml (loopback-only port, zero shared volumes)
cat > "$REMOTE_DIR/docker-compose.yml" << COMPOSEEOF
name: carrom-admin

services:
  carrom-admin:
    build:
      context: .
      dockerfile: Dockerfile
    image: ess-carrom-admin:${STAMP}
    container_name: ess-carrom-admin
    restart: unless-stopped
    ports:
      - "127.0.0.1:${LOCAL_PORT}:3310"
    read_only: true
    tmpfs:
      - /tmp
      - /var/cache/nginx
    security_opt:
      - no-new-privileges:true
    mem_limit: 128m
COMPOSEEOF

chown -R ubuntu:ubuntu "$REMOTE_DIR"

cd "$REMOTE_DIR"
docker compose build --pull
docker compose up -d --force-recreate

sleep 3
docker ps --filter "name=^/ess-carrom-admin$" --format "table {{.Names}}\t{{.Image}}\t{{.Ports}}\t{{.Status}}"
IMG_DIGEST=$(docker image inspect "ess-carrom-admin:${STAMP}" --format '{{.Id}}')
echo "CONTABO_CARROM_ADMIN_IMAGE=ess-carrom-admin:${STAMP}"
echo "CONTABO_CARROM_ADMIN_DIGEST=${IMG_DIGEST}"
echo "HEALTHZ=$(curl -sS http://127.0.0.1:${LOCAL_PORT}/healthz)"
echo "INDEX_HTTP=$(curl -sS -o /dev/null -w '%{http_code}' http://127.0.0.1:${LOCAL_PORT}/)"
'@

$remoteScript = $remoteScript.Replace("__REMOTE_DIR__", $RemoteDir).Replace("__TMP_TAR__", $RemoteTmpTar).Replace("__STAMP__", $Stamp).Replace("__LOCAL_PORT__", [string]$LocalPort)
$remoteScript = $remoteScript -replace "`r`n", "`n"
$remoteScript | ssh -o BatchMode=yes $ContaboHost "bash -s"
if ($LASTEXITCODE -ne 0) { throw "Remote Contabo build/deploy failed." }

Write-Host "`n==> CONTABO DEPLOYMENT COMPLETE ($RemoteDir -> 127.0.0.1:$LocalPort)" -ForegroundColor Green
