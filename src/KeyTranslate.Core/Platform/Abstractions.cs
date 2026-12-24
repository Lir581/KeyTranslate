namespace KeyTranslate.Core.Platform;

public enum HotkeyAction
{
    Translate,
    ShowTranslation,
    ToggleAutoTranslate,
}

public enum SelectionMode
{
    ReplaceInPlace,
    AutoSelectParagraph,
    ReadOnlyPopup,
}

public sealed record SelectionResult(
    string TranslatedText,
    bool WasReplaced,
    string? FallbackReason = null,
    bool SkippedSilently = false)
{
    public static SelectionResult Skipped { get; } = new("", WasReplaced: false, SkippedSilently: true);
}

public interface IHotkeyService : IDisposable
{
    event EventHandler<HotkeyAction>? Pressed;

    IReadOnlyList<string> Register(IReadOnlyDictionary<HotkeyAction, Hotkey> hotkeys);

    void UnregisterAll();
}

public interface ITypingMonitor : IDisposable
{
    event EventHandler? TypingDetected;
    event EventHandler? TypingCanceled;
    bool IsEnabled { get; set; }
}

public interface ISelectionReplacer
{
    Task<SelectionResult> ProcessSelectionAsync(
        Func<string, CancellationToken, Task<string>> transform,
        SelectionMode mode,
        CancellationToken cancellationToken);
}

public interface IStartupRegistration
{
    bool IsSupported { get; }
    void Apply(bool enabled);
}

public interface ISecretStore
{
    string Read(string name);
    void Write(string name, string value);
}

public interface IPlatformServices : IDisposable
{
    IHotkeyService Hotkeys { get; }
    ITypingMonitor Typing { get; }
    ISelectionReplacer Selection { get; }
    IStartupRegistration Startup { get; }
    ISecretStore Secrets { get; }
}
