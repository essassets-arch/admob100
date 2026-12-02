<#
.SYNOPSIS
  Emperor Smart Solutions (ESS) — Ultra-Lean Survival Stack Deployer (~$15.90/mo on AWS)
  1. Exports short-lived STS credentials from `aws login --profile ess-prod` strictly in memory.
  2. Provisions ECR, S3 Daily Backups, Hardened EC2 t4g.small (ARM64), Static Elastic IP & AWS Budgets (+$20 credit!).
  3. Builds & pushes ARM64 Docker images (Super Admin, Platform Core, Carrom API) to private AWS ECR.
  4. Runs zero-SSH AWS SSM deployment on the EC2 server -> starts Postgres, Redis, APIs, Super Admin & Caddy Auto-HTTPS!
#>
param(
  [string]$AwsProfile = "ess-prod",
  [string]$Region = "ap-southeast-2"
)

$ErrorActionPreference = "Stop"
$env:Path = "C:\tools\terraform;C:\tools\aws-cli\Amazon\AWSCLIV2;$env:Path"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$TfDir = Join-Path $RepoRoot "infrastructure\ess-aws-survival"

Write-Host "==> 1. Verifying AWS session & exporting short-lived STS credentials..." -ForegroundColor Cyan
$creds = aws configure export-credentials --profile $AwsProfile --format process | ConvertFrom-Json
$env:AWS_ACCESS_KEY_ID     = $creds.AccessKeyId
$env:AWS_SECRET_ACCESS_KEY = $creds.SecretAccessKey
$env:AWS_SESSION_TOKEN     = $creds.SessionToken
$env:AWS_REGION            = $Region

$ident = aws sts get-caller-identity --output json | ConvertFrom-Json
$accountId = $ident.Account
Write-Host "    Connected to AWS Account: $accountId ($Region)" -ForegroundColor Green

$ecrBase = "$accountId.dkr.ecr.$Region.amazonaws.com"
$tag = (git -C $RepoRoot rev-parse --short HEAD 2>$null)
if (-not $tag) { $tag = "v1" }

Write-Host "==> 2. Applying Ultra-Lean Survival Terraform stack in $Region..." -ForegroundColor Cyan
Push-Location $TfDir
try {
  terraform init -input=false
  terraform apply -auto-approve -input=false -var="aws_region=$Region"

  $staticIp   = (terraform output -raw server_static_ip)
  $instanceId = (terraform output -raw ec2_instance_id)
  $bucketName = (terraform output -raw backup_s3_bucket)
  Write-Host "    Server Static IP : $staticIp" -ForegroundColor Green
  Write-Host "    EC2 Instance ID  : $instanceId" -ForegroundColor Green
  Write-Host "    Backup S3 Bucket : $bucketName" -ForegroundColor Green
} finally {
  Pop-Location
}

Write-Host "==> 3. Enabling ARM64 binfmt, logging into AWS ECR ($ecrBase) & pushing ARM64 production images..." -ForegroundColor Cyan
docker run --privileged --rm tonistiigi/binfmt --install arm64 | Out-Null

# Isolated temp DOCKER_CONFIG with credsStore="" bypasses Windows Credential Manager 2560-byte cap on ECR tokens and wipes itself immediately!
$tmpDockerCfg = Join-Path $env:TEMP ("ess_docker_cfg_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $tmpDockerCfg | Out-Null
$prevDockerCfg = $env:DOCKER_CONFIG
$prevDockerHost = $env:DOCKER_HOST
$env:DOCKER_CONFIG = $tmpDockerCfg
$env:DOCKER_HOST = "npipe:////./pipe/dockerDesktopLinuxEngine"

try {
  $ecrPw = (aws ecr get-login-password --region $Region).Trim()
  if (-not $ecrPw) { Write-Error "Failed to get ECR login password." }
  $basicAuth = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes("AWS:$ecrPw"))
  $cfgObj = @{
    credsStore = ""
    auths = @{
      $ecrBase = @{ auth = $basicAuth }
    }
  }
  $cfgObj | ConvertTo-Json -Depth 4 | Set-Content -Path (Join-Path $tmpDockerCfg "config.json") -Encoding ascii

  $builds = @(
    @{ Name = "ess-super-admin";       Dockerfile = "apps/ess-super-admin/Dockerfile" },
    @{ Name = "ess-platform-core-api"; Dockerfile = "services/ess-platform-core-api/Dockerfile" },
    @{ Name = "carrom-aws-api";        Dockerfile = "services/carrom-aws-api/Dockerfile" }
  )
  foreach ($b in $builds) {
    $imgTag    = "$ecrBase/$($b.Name):$tag"
    $imgLatest = "$ecrBase/$($b.Name):latest"
    Write-Host "    Building & pushing ARM64 image: $imgLatest ..." -ForegroundColor Yellow
    docker --config $tmpDockerCfg buildx build --platform linux/arm64 --provenance=false -f (Join-Path $RepoRoot $b.Dockerfile) -t $imgTag -t $imgLatest --load $RepoRoot
    if ($LASTEXITCODE -ne 0) {
      Write-Error "Docker buildx failed for $($b.Name) with exit code $LASTEXITCODE"
    }
    docker --config $tmpDockerCfg push $imgLatest
    if ($LASTEXITCODE -ne 0) { Write-Error "Docker push failed for $imgLatest" }
    docker --config $tmpDockerCfg push $imgTag
    if ($LASTEXITCODE -ne 0) { Write-Error "Docker push failed for $imgTag" }
  }
} finally {
  $env:DOCKER_CONFIG = $prevDockerCfg
  $env:DOCKER_HOST = $prevDockerHost
  Remove-Item $tmpDockerCfg -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "==> 4. Waiting for EC2 SSM agent & cloud-init Docker bootstrap..." -ForegroundColor Cyan
$ssmReady = $false
for ($i = 0; $i -lt 36; $i++) {
  $st = aws ssm describe-instance-information --region $Region --filters "Key=InstanceIds,Values=$instanceId" --query "InstanceInformationList[0].PingStatus" --output text 2>$null
  if ($st -eq "Online") { $ssmReady = $true; break }
  Start-Sleep -Seconds 5
}
if (-not $ssmReady) {
  Write-Error "SSM agent did not come online within 3 minutes for $instanceId."
}

Write-Host "==> 5. Pulling images & booting live stack via AWS SSM (zero public SSH)..." -ForegroundColor Cyan
$remoteCmd = @(
  "set -euo pipefail",
  "for i in {1..40}; do command -v docker >/dev/null 2>&1 && test -f /opt/ess/docker-compose.yml && break; sleep 5; done",
  "source /opt/ess/.env",
  "aws ecr get-login-password --region $Region | docker login --username AWS --password-stdin $ecrBase",
  "cd /opt/ess && docker compose pull",
  "cd /opt/ess && docker compose up -d postgres redis",
  "sleep 8",
  "test -x /opt/ess/backup-db.sh && /opt/ess/backup-db.sh || true",
  "cd /opt/ess && docker compose run --rm --no-deps platform_core sh -c './services/ess-platform-core-api/node_modules/.bin/prisma db push --schema=services/ess-platform-core-api/prisma/schema.prisma --skip-generate'",
  "cd /opt/ess && docker compose run --rm --no-deps carrom_api sh -c './services/carrom-aws-api/node_modules/.bin/prisma db push --schema=services/carrom-aws-api/prisma/schema.prisma --skip-generate'",
  "cd /opt/ess && docker compose up -d",
  "sleep 6",
  "docker compose -f /opt/ess/docker-compose.yml ps",
  "curl -fsS http://127.0.0.1/health || true",
  "echo ''",
  "curl -fsS http://127.0.0.1/app-ads.txt || true"
)
$paramsFile = Join-Path $env:TEMP "ess_ssm_deploy_params.json"
@{ commands = $remoteCmd } | ConvertTo-Json -Depth 4 | Set-Content -Path $paramsFile -Encoding ascii
$cmdId = aws ssm send-command --region $Region --instance-ids $instanceId --document-name "AWS-RunShellScript" --parameters "file://$paramsFile" --query "Command.CommandId" --output text
Remove-Item $paramsFile -Force -ErrorAction SilentlyContinue
if (-not $cmdId) { Write-Error "Failed to submit SSM command." }
Write-Host "    SSM Command ID: $cmdId (waiting for completion...)" -ForegroundColor Cyan

for ($i = 0; $i -lt 60; $i++) {
  Start-Sleep -Seconds 5
  $inv = aws ssm get-command-invocation --region $Region --command-id $cmdId --instance-id $instanceId --output json 2>$null | ConvertFrom-Json
  if ($inv.Status -in @("Success","Failed","TimedOut","Cancelled")) {
    Write-Host "    SSM Status: $($inv.Status)" -ForegroundColor Green
    Write-Output $inv.StandardOutputContent
    if ($inv.StandardErrorContent) { Write-Output "STDERR:`n$($inv.StandardErrorContent)" }
    if ($inv.Status -ne "Success") { Write-Error "Remote SSM deployment failed with status $($inv.Status)" }
    break
  }
}

Write-Host "`n==> LIVE DEPLOYMENT COMPLETE!" -ForegroundColor Green
Write-Host "    Static IP (Point Hostinger A records admin, api, carrom here): $staticIp" -ForegroundColor Yellow
