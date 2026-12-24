using KeyTranslate.Core;
using KeyTranslate.Core.Platform;

namespace KeyTranslate.App;

internal sealed class UnsupportedPlatformServices : IPlatformServices, IHotkeyService, ITypingMonitor, ISelectionReplacer, IStartupRegistration, ISecretStore
{
    private const string Message = "Translating selected text is not supported on this operating system yet.";

    public IHotkeyService Hotkeys => this;
    public ITypingMonitor Typing => this;
    public ISelectionReplacer Selection => this;
    public IStartupRegistration Startup => this;
    public ISecretStore Secrets => this;

#pragma warning disable CS0067
    public event EventHandler<HotkeyAction>? Pressed;
    public event EventHandler? TypingDetected;
    public event EventHandler? TypingCanceled;
#pragma warning restore CS0067

    public IReadOnlyList<string> Register(IReadOnlyDictionary<HotkeyAction, Hotkey> hotkeys) => [Message];
    public void UnregisterAll() { }
    public bool IsEnabled { get; set; }
    public Task<SelectionResult> ProcessSelectionAsync(Func<string, CancellationToken, Task<string>> transform, SelectionMode mode, CancellationToken cancellationToken)
        => throw new UserFacingException(Message);
    public bool IsSupported => false;
    public void Apply(bool enabled) { }
    public string Read(string name) => "";
    public void Write(string name, string value) { }
    public void Dispose() { }
}
