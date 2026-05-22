param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repoRoot "Ncm2Mp3.App\Ncm2Mp3.App.csproj"
$publishDir = Join-Path $repoRoot "dist\Q-NCM2E"
$installerScript = Join-Path $repoRoot "packaging\Q-NCM2E.iss"
$installerDir = Join-Path $repoRoot "dist\installers"

Get-Process Q-NCM2E, Ncm2Mp3 -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

dotnet publish $appProject `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -o $publishDir `
    /p:Version=$Version `
    /p:FileVersion="$Version.0" `
    /p:AssemblyVersion="$Version.0"

$isccCandidates = @(@(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe",
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe")
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -Unique)

if (-not $isccCandidates) {
    throw "ISCC.exe not found. Install Inno Setup 6 first, then rerun tools\build-release.ps1."
}

New-Item -ItemType Directory -Path $installerDir -Force | Out-Null

& $isccCandidates[0] "/DMyAppVersion=$Version" $installerScript

Write-Host ""
Write-Host "Publish folder: $publishDir"
Write-Host "Installer folder: $installerDir"
