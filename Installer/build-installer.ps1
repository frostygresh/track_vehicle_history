<#
.SYNOPSIS
    Publishes a self-contained unpackaged Release build of Vehicle History Tracker
    and compiles a Windows Setup installer (.exe) with mandatory GNU GPL v3.0 license acceptance.

.PARAMETER Platform
    Target architecture (x64, x86, or ARM64). Defaults to x64.

.PARAMETER Version
    Installer version string embedded in the output filename and Windows metadata. Defaults to 1.0.0.

.EXAMPLE
    .\Installer\build-installer.ps1 -Platform x64 -Version 1.0.0
#>
param(
    [ValidateSet("x64", "x86", "ARM64")]
    [string]$Platform = "x64",

    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "Track Vehicle History\Track Vehicle History.csproj"
$issPath = Join-Path $PSScriptRoot "VehicleHistoryTracker.iss"
$rid = "win-" + $Platform.ToLowerInvariant()
$publishDir = Join-Path $repoRoot "Track Vehicle History\bin\$Platform\Release\net10.0-windows10.0.19041.0\$rid\publish"

Write-Host "Publishing self-contained unpackaged Release build ($Platform / $rid)..." -ForegroundColor Cyan
dotnet publish $projectPath `
    -c Release `
    -p:Platform=$Platform `
    -r $rid `
    -p:WindowsPackageType=None `
    -p:SelfContained=true `
    -p:WindowsAppSDKSelfContained=true `
    -p:PublishTrimmed=false `
    -p:Version=$Version `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

# Locate Inno Setup 6 compiler (ISCC.exe)
$isccCandidates = @(
    (Get-Command "ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source),
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) }

$iscc = $isccCandidates | Select-Object -First 1
if (-not $iscc) {
    Write-Warning "Inno Setup 6 (ISCC.exe) was not found."
    Write-Host "Install it with: winget install JRSoftware.InnoSetup" -ForegroundColor Yellow
    Write-Host "Then re-run this script to generate the Setup .exe installer." -ForegroundColor Yellow
    exit 1
}

Write-Host "Compiling Windows installer with Inno Setup..." -ForegroundColor Cyan
$archLabel = $Platform.ToLowerInvariant()
& $iscc `
    "/DAppVersion=$Version" `
    "/DPlatformArch=$archLabel" `
    "/DPublishDir=$publishDir" `
    $issPath

if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
}

Write-Host "Installer created in $(Join-Path $PSScriptRoot 'Output')" -ForegroundColor Green

