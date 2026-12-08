<#
.SYNOPSIS
    Zero-Mac Windows PowerShell 5.1 Helper for Generating Apple Distribution CSR, Converting Apple .cer -> .p12,
    and Encoding Base64 Signing Assets for GitHub Actions (carrom-ios-appstore.yml).
    Stores ALL private keys strictly inside C:\Users\SYSTEM3\.ess-vault\ios\ (NEVER inside Git!).
#>
param(
    [ValidateSet("GenerateCsr", "BuildP12AndEncode", "csr", "package")]
    [string]$Step = "GenerateCsr",
    [string]$VaultDir = "C:\Users\SYSTEM3\.ess-vault\ios",
    [string]$AppleCertCerPath = "",
    [string]$ProvisionProfilePath = "",
    [string]$AscApiKeyP8Path = "",
    [string]$P12Password = "",
    [string]$Email = "emperorsmartsolutions@gmail.com",
    [string]$CommonName = "Emperor Smart Solutions iOS Distribution"
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $VaultDir | Out-Null

$openssl = (Get-Command openssl -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source)
if (-not $openssl) {
    $gitOpenSsl = "C:\Program Files\Git\usr\bin\openssl.exe"
    if (Test-Path $gitOpenSsl) { $openssl = $gitOpenSsl }
}
if (-not $openssl) {
    throw "OpenSSL not found in PATH or Git for Windows (C:\Program Files\Git\usr\bin\openssl.exe)."
}

$keyFile = Join-Path $VaultDir "apple_ios_dist.key"
$csrFile = Join-Path $VaultDir "apple_ios_dist.certSigningRequest"
$pemFile = Join-Path $VaultDir "apple_ios_dist.pem"
$p12File = Join-Path $VaultDir "apple_ios_dist.p12"

if ($Step -eq "GenerateCsr" -or $Step -eq "csr") {
    if (-not (Test-Path $keyFile)) {
        & $openssl genrsa -out $keyFile 2048
        if ($LASTEXITCODE -ne 0) { throw "Failed to generate RSA-2048 private key." }
    }
    $cnfFile = Join-Path $VaultDir "openssl_csr.cnf"
    @"
[req]
distinguished_name = req_distinguished_name
prompt = no

[req_distinguished_name]
C = IN
CN = $CommonName
emailAddress = $Email
"@ | Set-Content -Path $cnfFile -Encoding ASCII

    $prevConf = $env:OPENSSL_CONF
    $env:OPENSSL_CONF = $cnfFile
    try {
        & $openssl req -new -key $keyFile -out $csrFile -config $cnfFile
        if ($LASTEXITCODE -ne 0) { throw "Failed to generate CSR." }
    } finally {
        $env:OPENSSL_CONF = $prevConf
    }

    Write-Host ""
    Write-Host "CSR READY (Zero Mac Needed!):" -ForegroundColor Green
    Write-Host "  Upload this file to Apple Developer Portal -> Certificates -> + -> Apple Distribution:"
    Write-Host "  $csrFile" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Next step after downloading ios_distribution.cer, .mobileprovision, and AuthKey_*.p8 into $VaultDir :"
    Write-Host "  powershell -ExecutionPolicy Bypass -File scripts/ios/GenerateAppleCsrAndSecretsHelper.ps1 -Step package"
    exit 0
}

if ($Step -eq "BuildP12AndEncode" -or $Step -eq "package") {
    if (-not (Test-Path $keyFile)) { throw "Private key not found at $keyFile. Run -Step csr first." }

    # Auto-discover downloaded Apple files inside VaultDir if paths were omitted
    if ([string]::IsNullOrWhiteSpace($AppleCertCerPath)) {
        $foundCer = Get-ChildItem -Path $VaultDir -Filter "*.cer" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($foundCer) { $AppleCertCerPath = $foundCer.FullName }
    }
    if ([string]::IsNullOrWhiteSpace($ProvisionProfilePath)) {
        $foundProf = Get-ChildItem -Path $VaultDir -Filter "*.mobileprovision" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($foundProf) { $ProvisionProfilePath = $foundProf.FullName }
    }
    if ([string]::IsNullOrWhiteSpace($AscApiKeyP8Path)) {
        $foundP8 = Get-ChildItem -Path $VaultDir -Filter "*.p8" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($foundP8) { $AscApiKeyP8Path = $foundP8.FullName }
    }

    if (-not $AppleCertCerPath -or -not (Test-Path $AppleCertCerPath)) { throw "Apple .cer file not found in $VaultDir. Pass -AppleCertCerPath <path.cer>." }

    $plainPass = $P12Password
    if ([string]::IsNullOrWhiteSpace($plainPass)) {
        $secPass = Read-Host -Prompt "Enter a strong password to protect your .p12 certificate (used for GitHub secret APPLE_CERT_PASSWORD)" -AsSecureString
        $plainPass = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secPass))
    }
    if ([string]::IsNullOrWhiteSpace($plainPass)) { throw "Password cannot be empty." }

    & $openssl x509 -in $AppleCertCerPath -inform DER -out $pemFile -outform PEM
    if ($LASTEXITCODE -ne 0) { throw "Failed to convert Apple .cer to PEM." }

    # Use 3DES + SHA1 PKCS12 ciphers (built into OpenSSL 3 default provider & universally accepted by macOS security import)
    & $openssl pkcs12 -export -certpbe PBE-SHA1-3DES -keypbe PBE-SHA1-3DES -macalg sha1 -inkey $keyFile -in $pemFile -out $p12File -passout "pass:$plainPass"
    if ($LASTEXITCODE -ne 0) { throw "Failed to export .p12 bundle." }

    $outTxt = Join-Path $VaultDir "github_secrets_base64.txt"
    $lines = @()
    $lines += "APPLE_CERT_P12_BASE64=" + [Convert]::ToBase64String([IO.File]::ReadAllBytes($p12File))
    if ($ProvisionProfilePath -and (Test-Path $ProvisionProfilePath)) {
        $lines += "APPLE_PROVISION_PROFILE_BASE64=" + [Convert]::ToBase64String([IO.File]::ReadAllBytes($ProvisionProfilePath))
    }
    if ($AscApiKeyP8Path -and (Test-Path $AscApiKeyP8Path)) {
        $lines += "ASC_API_KEY_P8_BASE64=" + [Convert]::ToBase64String([IO.File]::ReadAllBytes($AscApiKeyP8Path))
    }
    [IO.File]::WriteAllLines($outTxt, $lines)

    Write-Host ""
    Write-Host "SUCCESS! Base64 GitHub Secrets written privately inside your local vault (NEVER commit to Git):" -ForegroundColor Green
    Write-Host "  .p12:     $p12File"
    Write-Host "  Profile:  $ProvisionProfilePath"
    Write-Host "  API Key:  $AscApiKeyP8Path"
    Write-Host "  Secrets:  $outTxt" -ForegroundColor Cyan
}
