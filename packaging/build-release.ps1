param(
    [string]$Version = "2.0.0"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

dotnet test --project tests\KeyTranslate.Core.Tests\KeyTranslate.Core.Tests.csproj -c Release

dotnet publish src\KeyTranslate.App\KeyTranslate.App.csproj `
    -c Release -r win-x64 --self-contained true `
    -p:Version=$Version `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    -o publish\win-x64

New-Item -ItemType Directory -Force -Path dist, publish\portable | Out-Null
Copy-Item publish\win-x64\KeyTranslate.exe publish\portable\ -Force
Copy-Item LICENSE.md, README.md publish\portable\ -Force
Compress-Archive -Path publish\portable\* -DestinationPath dist\KeyTranslate-Portable-win-x64.zip -Force

$iscc = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if (Test-Path $iscc) {
    & $iscc "/DAppVersion=$Version" "/DPublishDir=..\publish\win-x64" "/DOutputDir=..\dist" "packaging\installer.iss"
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File packaging\winget\generate-manifests.ps1 `
        -Version $Version `
        -InstallerPath "dist\KeyTranslate-Setup-win-x64.exe" `
        -OutputRoot "dist\winget"
} else {
    Write-Host "Inno Setup 6 not found locally; skipped KeyTranslate-Setup-win-x64.exe (GitHub Actions builds it automatically on v* tags)."
}
