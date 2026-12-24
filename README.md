# KeyTranslate

KeyTranslate is a lightweight Windows 10/11 utility for instant in-place translation of selected or typed text — free out of the box, with optional AI providers.

Current release: **v2.0.0** (built on **Avalonia 12** and **.NET 10**).

## Install

### Via WinGet (once published to `winget-pkgs`)
```powershell
winget install Lir581.KeyTranslate
```

### From GitHub Releases
Download either from [Releases](https://github.com/Lir581/KeyTranslate/releases):
- **`KeyTranslate-Setup-win-x64.exe`** — user-level installer with Start Menu shortcut and uninstaller (no administrator privileges or separate .NET install needed).
- **`KeyTranslate-Portable-win-x64.zip`** — standalone self-contained single-file `KeyTranslate.exe`.

## Features

- **Translate & replace (`F8`)** — select text in any editor or chat and replace it in place. Pressing the hotkey again cancels an in-progress request.
- **Translation popup (`Shift+F8` or automatic fallback)** — when reading a web page, PDF, chat history, or any read-only field where text cannot be replaced, KeyTranslate automatically opens a floating popup near the cursor with one-click **Copy** (`Esc` to close).
- **Safe Auto-Translate (`F7`)** — translates the current paragraph after a configurable typing pause (1–30s):
  - automatically skips terminals (`cmd`, `PowerShell`, `Windows Terminal`), spreadsheets (`Excel`), code editors/IDEs (`VS Code`, `Visual Studio`, `Rider`), and password fields (Win32 + UI Automation);
  - pressing `Enter` or `Esc` resets the pause timer so sending a chat message never triggers an empty-box error.
- **Zero-config & Bring-Your-Own AI providers** — works immediately without keys via **MyMemory** (5,000 chars/day anonymous, or **50,000 chars/day** with an optional email), plus built-in presets for free-tier AI APIs (**Groq**, **Google Gemini**, **OpenRouter**) and local **Ollama / Custom OpenAI-compatible** endpoints.
- **Secure & non-destructive** — API keys are stored in **Windows Credential Manager** (never in JSON files). Clipboard contents (all standard formats, including images and rich data) are snapshotted and restored only after delayed rendering (`WM_RENDERFORMAT`) confirms the paste was consumed, without polluting Windows `Win+V` history.
- **Click-to-record hotkeys & Windows 11 Light/Dark UI** — flat hairline layout with crimson-precision pill actions, monospace hotkey keycaps, one-click **Test** button for providers, **System / Light / Dark** polarity toggle, and live **English / Русский / Українська** UI localization.

## Architecture

- `src/KeyTranslate.Core` — platform-independent translators (`MyMemoryTranslator`, `OpenAiCompatibleTranslator`, `TextChunker`), `Settings` / `SettingsStore` (`%AppData%\KeyTranslate\settings.json` with v1 migration), `Localization` (`EN`/`RU`/`UK`), `Hotkey` parser, `TranslationController`, and platform interfaces.
- `src/KeyTranslate.Platform.Windows` — Win32 implementation (`RegisterHotKey`, `SetWindowsHookEx` with injected-input & shortcut filtering, `ForegroundInspector` process/UIA password guards, `SendInput`, delayed-rendering `Win32Clipboard`, `WindowsSecretStore`, startup registry).
- `src/KeyTranslate.App` — Avalonia 12 MVVM desktop UI (`MainWindow`, `ResultWindow`, `HotkeyBox`), system tray menu, and single-instance named-pipe activation.
- `tests/KeyTranslate.Core.Tests` — xUnit v3 unit and Windows platform integration tests (72 tests).
- `packaging/` — Inno Setup installer (`installer.iss`), WinGet manifest generator (`winget/generate-manifests.ps1`), and local release packaging script (`build-release.ps1`).

*(Looking for the legacy v1.1.0 WinForms source? See the [`v1` branch](https://github.com/Lir581/KeyTranslate/tree/v1).)*

## Build and test

Requirements: Windows 10/11 x64 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet build KeyTranslate.slnx -c Release
dotnet test --project tests\KeyTranslate.Core.Tests\KeyTranslate.Core.Tests.csproj
```

To publish a standalone self-contained single-file executable:

```powershell
dotnet publish src\KeyTranslate.App\KeyTranslate.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
