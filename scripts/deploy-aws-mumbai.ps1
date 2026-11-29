<#
.SYNOPSIS
  Emperor Smart Solutions (ESS) — AWS ap-south-1 (Mumbai) One-Command Production Deployer
  Account: emperorsmartsolutions@gmail.com | Domain: emperorsmartsolutions.com
  Tier: Launch-Optimized (~$45-$75/mo, protected by $25/$50/$100 Budgets alerts for $200 signup credit)
#>
param(
  [string]$AwsProfile = "ess-prod",
  [string]$Region = "ap-south-1",
  [string]$DeploymentTier = "launch",
  [string]$AcmCertArn = "",
  [switch]$SkipDockerPush
)

$ErrorActionPreference = "Stop"
$env:Path = "C:\tools\terraform;C:\tools\aws-cli\Amazon\AWSCLIV2;$env:Path"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$TfDir = Join-Path $RepoRoot "infrastructure\ess-aws-terraform"

if (-not (Get-Command aws -ErrorAction SilentlyContinue)) {
  Write-Error "AWS CLI v2 not found. Install via: winget install Amazon.AWSCLI"
}
if (-not (Get-Command terraform -ErrorAction SilentlyContinue)) {
  Write-Error "Terraform CLI not found. Install via: winget install Hashicorp.Terraform"
}

Write-Host "==> Verifying AWS IAM identity for profile '$AwsProfile'..." -ForegroundColor Cyan
$identity = aws sts get-caller-identity --profile $AwsProfile --output json | ConvertFrom-Json
$accountId = $identity.Account
Write-Host "    Connected to AWS Account: $accountId ($($identity.Arn))" -ForegroundColor Green

$ecrBase = "$accountId.dkr.ecr.$Region.amazonaws.com"
$tag = (git -C $RepoRoot rev-parse --short HEAD)
if (-not $tag) { $tag = "v1" }

Write-Host "==> Initializing Terraform in $TfDir..." -ForegroundColor Cyan
Push-Location $TfDir
try {
  terraform init -upgrade

  if (-not $SkipDockerPush) {
    Write-Host "==> Ensuring ECR repositories exist..." -ForegroundColor Cyan
    terraform apply -auto-approve `
      -target="aws_ecr_repository.services" `
      -var="aws_region=$Region" `
      -var="deployment_tier=$DeploymentTier"

    Write-Host "==> Logging into AWS ECR ($ecrBase)..." -ForegroundColor Cyan
    aws ecr get-login-password --region $Region --profile $AwsProfile | docker login --username AWS --password-stdin $ecrBase

    $builds = @(
      @{ Name = "ess-super-admin";       Dockerfile = "apps/ess-super-admin/Dockerfile" },
      @{ Name = "ess-platform-core-api"; Dockerfile = "services/ess-platform-core-api/Dockerfile" },
      @{ Name = "carrom-aws-api";        Dockerfile = "services/carrom-aws-api/Dockerfile" }
    )
    foreach ($b in $builds) {
      $img = "$ecrBase/$($b.Name):$tag"
      Write-Host "==> Building & pushing $img..." -ForegroundColor Cyan
      docker build -f (Join-Path $RepoRoot $b.Dockerfile) -t $img $RepoRoot
      docker push $img
    }
  }

  Write-Host "==> Applying full AWS Mumbai stack (tier=$DeploymentTier)..." -ForegroundColor Cyan
  terraform apply `
    -var="aws_region=$Region" `
    -var="deployment_tier=$DeploymentTier" `
    -var="root_domain=emperorsmartsolutions.com" `
    -var="super_admin_image=$ecrBase/ess-super-admin:$tag" `
    -var="platform_core_image=$ecrBase/ess-platform-core-api:$tag" `
    -var="pod_carrom_image=$ecrBase/carrom-aws-api:$tag" `
    -var="acm_certificate_arn=$AcmCertArn"

  Write-Host "`n==> DEPLOYMENT OUTPUTS (Paste ACM CNAMEs + ALB CNAMEs into Hostinger DNS for emperorsmartsolutions.com):" -ForegroundColor Green
  terraform output
} finally {
  Pop-Location
}
