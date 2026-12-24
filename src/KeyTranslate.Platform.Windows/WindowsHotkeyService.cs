using System.Runtime.InteropServices;
using KeyTranslate.Core;
using KeyTranslate.Core.Platform;

namespace KeyTranslate.Platform.Windows;

internal sealed class WindowsHotkeyService : IHotkeyService
{
    private readonly MessageWindow window;
    private readonly Dictionary<int, HotkeyAction> registered = [];

    public event EventHandler<HotkeyAction>? Pressed;

    public WindowsHotkeyService(MessageWindow window)
    {
        this.window = window;
        window.MessageReceived += OnMessage;
    }

    private bool OnMessage(uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message != Native.WmHotkey || !registered.TryGetValue(wParam.ToInt32(), out var action)) return false;
        Pressed?.Invoke(this, action);
        return true;
    }

    public IReadOnlyList<string> Register(IReadOnlyDictionary<HotkeyAction, Hotkey> hotkeys)
    {
        UnregisterAll();
        var errors = new List<string>();
        var id = 1;
        foreach (var (action, hotkey) in hotkeys)
        {
            uint vk;
            try { vk = VirtualKeys.FromKeyName(hotkey.Key); }
            catch (UserFacingException e) { errors.Add(e.Message); continue; }

            var modifiers = VirtualKeys.FromModifiers(hotkey.Modifiers) | Native.ModNoRepeat;
            if (Native.RegisterHotKey(window.Handle, id, modifiers, vk))
                registered[id] = action;
            else
                errors.Add($"{hotkey} is already in use by another app (error {Marshal.GetLastWin32Error()}).");
            id++;
        }
        return errors;
    }

    public void UnregisterAll()
    {
        foreach (var id in registered.Keys) Native.UnregisterHotKey(window.Handle, id);
        registered.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        window.MessageReceived -= OnMessage;
    }
}
