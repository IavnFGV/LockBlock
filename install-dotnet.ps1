#Requires -Version 5.1
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$RuntimePackage = "Microsoft.DotNet.DesktopRuntime.10"
$DownloadPage = "https://dotnet.microsoft.com/download/dotnet/10.0"

function Test-DesktopRuntime {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        return $false
    }

    $runtimes = @(dotnet --list-runtimes 2>$null)
    return [bool]($runtimes | Where-Object {
        $_ -match '^Microsoft\.WindowsDesktop\.App 10\.'
    })
}

Write-Host "LockBlock requires Microsoft .NET 10 Desktop Runtime (x64)." -ForegroundColor Cyan

if (Test-DesktopRuntime) {
    Write-Host ".NET 10 Desktop Runtime is already installed." -ForegroundColor Green
    exit 0
}

$winget = Get-Command winget -ErrorAction SilentlyContinue
if (-not $winget) {
    Write-Host "WinGet is not available. Opening the official Microsoft download page..." -ForegroundColor Yellow
    Start-Process $DownloadPage
    Write-Host "Download and install the Windows x64 Desktop Runtime, then run LockBlock.exe." -ForegroundColor Yellow
    exit 1
}

Write-Host "Installing the official Microsoft package with WinGet..." -ForegroundColor Cyan
winget install --id $RuntimePackage --exact `
    --accept-package-agreements --accept-source-agreements

if ($LASTEXITCODE -ne 0) {
    Write-Host "Installation did not complete. Opening the official Microsoft download page..." -ForegroundColor Yellow
    Start-Process $DownloadPage
    exit $LASTEXITCODE
}

Write-Host ".NET 10 Desktop Runtime installation completed." -ForegroundColor Green
Write-Host "You can now run LockBlock.exe." -ForegroundColor Green
