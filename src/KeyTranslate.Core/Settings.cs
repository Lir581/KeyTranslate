using KeyTranslate.Core.Translation;

namespace KeyTranslate.Core;

public sealed record Settings
{
    public const int MinDelaySeconds = 1;
    public const int MaxDelaySeconds = 30;

    public string Source { get; init; } = "";
    public string Target { get; init; } = "";
    public string Hotkey { get; init; } = "F8";
    public string PopupHotkey { get; init; } = "Shift+F8";
    public string AutoToggleHotkey { get; init; } = "F7";
    public bool AutoTranslate { get; init; }
    public bool RunAtStartup { get; init; }
    public int DelaySeconds { get; init; } = 2;

    public TranslationProvider Provider { get; init; } = TranslationProvider.MyMemory;
    public string MyMemoryEmail { get; init; } = "";
    public string AiModel { get; init; } = "";
    public string CustomEndpoint { get; init; } = "";
    public AppTheme Theme { get; init; } = AppTheme.System;
    public UiLanguage UiLanguage { get; init; } = UiLanguage.English;

    public bool LanguagesConfigured =>
        Languages.IsKnownSource(Source) && Languages.IsKnownTarget(Target);

    public Settings Normalize()
    {
        var hotkey = string.Equals(Hotkey, "Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(Hotkey)
            ? "F8"
            : Hotkey.Trim();
        var toggle = string.IsNullOrWhiteSpace(AutoToggleHotkey) ? "F7" : AutoToggleHotkey.Trim();
        var popup = (PopupHotkey ?? "").Trim();

        if (!string.IsNullOrEmpty(popup)
            && Core.Hotkey.TryParse(popup, out var parsedPopup, out _)
            && ((Core.Hotkey.TryParse(hotkey, out var parsedManual, out _) && parsedPopup == parsedManual)
                || (Core.Hotkey.TryParse(toggle, out var parsedToggle, out _) && parsedPopup == parsedToggle)))
        {
            popup = "";
        }

        return this with
        {
            Source = Languages.IsKnownSource(Source) ? Source : "",
            Target = Languages.IsKnownTarget(Target) ? Target : "",
            Hotkey = hotkey,
            PopupHotkey = popup,
            AutoToggleHotkey = toggle,
            DelaySeconds = Math.Clamp(DelaySeconds, MinDelaySeconds, MaxDelaySeconds),
            Provider = Enum.IsDefined(Provider) ? Provider : TranslationProvider.MyMemory,
            MyMemoryEmail = (MyMemoryEmail ?? "").Trim(),
            AiModel = (AiModel ?? "").Trim(),
            CustomEndpoint = (CustomEndpoint ?? "").Trim(),
            Theme = Enum.IsDefined(Theme) ? Theme : AppTheme.System,
            UiLanguage = Enum.IsDefined(UiLanguage) ? UiLanguage : UiLanguage.English,
        };
    }

    public void Validate()
    {
        if (!Languages.IsKnownSource(Source)) throw new UserFacingException("Choose a source language.");
        if (!Languages.IsKnownTarget(Target)) throw new UserFacingException("Choose a target language.");
        if (string.Equals(Source, Target, StringComparison.OrdinalIgnoreCase))
            throw new UserFacingException("Source and target languages must be different.");

        var manual = Core.Hotkey.Parse(Hotkey);
        var toggle = Core.Hotkey.Parse(AutoToggleHotkey);
        if (manual == toggle) throw new UserFacingException("The translate and auto-translate hotkeys must be different.");

        if (!string.IsNullOrWhiteSpace(PopupHotkey))
        {
            var popup = Core.Hotkey.Parse(PopupHotkey);
            if (popup == manual || popup == toggle)
                throw new UserFacingException("Each hotkey action must use a different key combination.");
        }

        if (!string.IsNullOrWhiteSpace(MyMemoryEmail) && !MyMemoryEmail.Contains('@'))
            throw new UserFacingException("Enter a valid email address for MyMemory (or leave it empty).");

        if (Provider == TranslationProvider.CustomOpenAi)
        {
            if (!Uri.TryCreate(CustomEndpoint, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new UserFacingException("Enter a valid http(s) URL for the custom AI endpoint.");
        }
    }
}
