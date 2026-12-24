param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [Parameter(Mandatory = $true)]
    [string]$InstallerPath,

    [string]$OutputRoot = "dist\winget",

    [string]$Repository = "Lir581/KeyTranslate",

    [string]$ReleaseDate = (Get-Date -Format "yyyy-MM-dd")
)

$ErrorActionPreference = 'Stop'

$cleanVersion = $Version.TrimStart('v', 'V')
if (-not (Test-Path $InstallerPath)) {
    throw "Installer file not found: $InstallerPath"
}

$sha256 = (Get-FileHash -Path $InstallerPath -Algorithm SHA256).Hash.ToUpperInvariant()
$installerFileName = Split-Path -Leaf $InstallerPath
$installerUrl = "https://github.com/$Repository/releases/download/v$cleanVersion/$installerFileName"
$repoUrl = "https://github.com/$Repository"

$manifestDir = Join-Path $OutputRoot "manifests\l\Lir581\KeyTranslate\$cleanVersion"
New-Item -ItemType Directory -Force -Path $manifestDir | Out-Null

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

$versionYaml = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.1.6.0.schema.json

PackageIdentifier: Lir581.KeyTranslate
PackageVersion: $cleanVersion
DefaultLocale: en-US
ManifestType: version
ManifestVersion: 1.6.0
"@

$installerYaml = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.1.6.0.schema.json

PackageIdentifier: Lir581.KeyTranslate
PackageVersion: $cleanVersion
InstallerLocale: en-US
Platform:
- Windows.Desktop
MinimumOSVersion: 10.0.17763.0
InstallerType: inno
Scope: user
InstallModes:
- interactive
- silent
- silentWithProgress
UpgradeBehavior: install
ReleaseDate: $ReleaseDate
Installers:
- Architecture: x64
  InstallerUrl: $installerUrl
  InstallerSha256: $sha256
ManifestType: installer
ManifestVersion: 1.6.0
"@

$enLocaleYaml = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.1.6.0.schema.json

PackageIdentifier: Lir581.KeyTranslate
PackageVersion: $cleanVersion
PackageLocale: en-US
Publisher: Lir581
PublisherUrl: https://github.com/Lir581
PublisherSupportUrl: $repoUrl/issues
Author: Lir581
PackageName: KeyTranslate
PackageUrl: $repoUrl
License: MIT
LicenseUrl: $repoUrl/blob/main/LICENSE.md
ShortDescription: Instant in-place translation of selected or typed text in Windows.
Description: >-
  KeyTranslate translates selected text in place with a global hotkey (F8),
  displays a floating popup for read-only pages (Shift+F8), and optionally
  auto-translates paragraphs after a typing pause (F7). Works out of the box
  without API keys via MyMemory, with optional Groq, Google Gemini, OpenRouter,
  and local Ollama support.
Moniker: keytranslate
Tags:
- avalonia
- clipboard
- hotkey
- productivity
- translate
- translation
- translator
- utility
ReleaseNotesUrl: $repoUrl/releases/tag/v$cleanVersion
ManifestType: defaultLocale
ManifestVersion: 1.6.0
"@

$ruLocaleYaml = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.locale.1.6.0.schema.json

PackageIdentifier: Lir581.KeyTranslate
PackageVersion: $cleanVersion
PackageLocale: ru-RU
Publisher: Lir581
PackageName: KeyTranslate
License: MIT
ShortDescription: Мгновенный перевод выделенного и набираемого текста в любом окне Windows.
ManifestType: locale
ManifestVersion: 1.6.0
"@

$ukLocaleYaml = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.locale.1.6.0.schema.json

PackageIdentifier: Lir581.KeyTranslate
PackageVersion: $cleanVersion
PackageLocale: uk-UA
Publisher: Lir581
PackageName: KeyTranslate
License: MIT
ShortDescription: Миттєвий переклад виділеного та набираного тексту в будь-якому вікні Windows.
ManifestType: locale
ManifestVersion: 1.6.0
"@

[System.IO.File]::WriteAllText((Join-Path $manifestDir "Lir581.KeyTranslate.yaml"), $versionYaml + "`n", $utf8NoBom)
[System.IO.File]::WriteAllText((Join-Path $manifestDir "Lir581.KeyTranslate.installer.yaml"), $installerYaml + "`n", $utf8NoBom)
[System.IO.File]::WriteAllText((Join-Path $manifestDir "Lir581.KeyTranslate.locale.en-US.yaml"), $enLocaleYaml + "`n", $utf8NoBom)
[System.IO.File]::WriteAllText((Join-Path $manifestDir "Lir581.KeyTranslate.locale.ru-RU.yaml"), $ruLocaleYaml + "`n", $utf8NoBom)
[System.IO.File]::WriteAllText((Join-Path $manifestDir "Lir581.KeyTranslate.locale.uk-UA.yaml"), $ukLocaleYaml + "`n", $utf8NoBom)

Write-Host "Generated WinGet manifests in: $manifestDir"
Write-Host "Installer SHA256: $sha256"
