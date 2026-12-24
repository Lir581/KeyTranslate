# Publishing `Lir581.KeyTranslate` to WinGet

Every tagged GitHub Release (`v2.0.0`, `v2.1.0`, …) automatically builds:

1. `KeyTranslate-Setup-win-x64.exe` (per-user Inno Setup installer, no admin prompt required)
2. `KeyTranslate-Portable-win-x64.zip` (standalone self-contained executable)
3. Validated WinGet manifests (`winget-manifests-<version>` workflow artifact) matching `microsoft/winget-pkgs`:
   - `manifests/l/Lir581/KeyTranslate/<version>/Lir581.KeyTranslate.yaml`
   - `manifests/l/Lir581/KeyTranslate/<version>/Lir581.KeyTranslate.installer.yaml`
   - `manifests/l/Lir581/KeyTranslate/<version>/Lir581.KeyTranslate.locale.en-US.yaml`
   - `manifests/l/Lir581/KeyTranslate/<version>/Lir581.KeyTranslate.locale.ru-RU.yaml`
   - `manifests/l/Lir581/KeyTranslate/<version>/Lir581.KeyTranslate.locale.uk-UA.yaml`

## 1. First-time submission (`v2.0.0`)

Once the `v2.0.0` tag finishes building on GitHub Actions and publishes `KeyTranslate-Setup-win-x64.exe` to GitHub Releases:

### Option A — Using the pre-generated manifests from GitHub Actions
1. Download the `winget-manifests-2.0.0` artifact from the GitHub Actions release run.
2. Fork [`microsoft/winget-pkgs`](https://github.com/microsoft/winget-pkgs), copy `manifests/l/Lir581/KeyTranslate/2.0.0/` into your fork, and open a Pull Request titled `New package: Lir581.KeyTranslate version 2.0.0`.

### Option B — One command via `wingetcreate`
```powershell
winget install Microsoft.WingetCreate
wingetcreate new https://github.com/Lir581/KeyTranslate/releases/download/v2.0.0/KeyTranslate-Setup-win-x64.exe --submit
```

## 2. Automatic updates for all future releases (`v2.0.1+`)

After the initial PR is merged into `microsoft/winget-pkgs`:
1. Create a classic GitHub Personal Access Token with `public_repo` scope.
2. Save it in `Lir581/KeyTranslate` → **Settings → Secrets and variables → Actions** as `WINGET_TOKEN`.
3. Every future `v*` tag push will automatically submit the updated WinGet PR via the `winget-publish` job in `.github/workflows/ci.yml`.
