using KeyTranslate.Core.Platform;

namespace KeyTranslate.Platform.Windows;

public sealed class WindowsPlatformServices : IPlatformServices
{
    private readonly MessageWindow window;
    private readonly Win32Clipboard clipboard;
    private readonly WindowsHotkeyService hotkeys;
    private readonly WindowsTypingMonitor typing;

    public WindowsPlatformServices()
    {
        window = new MessageWindow();
        clipboard = new Win32Clipboard(window);
        hotkeys = new WindowsHotkeyService(window);
        typing = new WindowsTypingMonitor();
        Selection = new WindowsSelectionReplacer(clipboard);
        Startup = new WindowsStartupRegistration();
        Secrets = new WindowsSecretStore();
    }

    public IHotkeyService Hotkeys => hotkeys;
    public ITypingMonitor Typing => typing;
    public ISelectionReplacer Selection { get; }
    public IStartupRegistration Startup { get; }
    public ISecretStore Secrets { get; }

    public void Dispose()
    {
        typing.Dispose();
        hotkeys.Dispose();
        clipboard.Dispose();
        window.Dispose();
    }
}
