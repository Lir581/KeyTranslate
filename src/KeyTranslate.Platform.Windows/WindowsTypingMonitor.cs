using System.Runtime.InteropServices;
using KeyTranslate.Core.Platform;

namespace KeyTranslate.Platform.Windows;

internal sealed class WindowsTypingMonitor : ITypingMonitor
{
    private readonly Native.LowLevelKeyboardProc callback;
    private readonly SynchronizationContext? context = SynchronizationContext.Current;
    private IntPtr hook;

    public event EventHandler? TypingDetected;
    public event EventHandler? TypingCanceled;

    public WindowsTypingMonitor()
    {
        callback = HookCallback;
    }

    public bool IsEnabled
    {
        get => hook != IntPtr.Zero;
        set
        {
            if (value == IsEnabled) return;
            if (value)
            {
                hook = Native.SetWindowsHookEx(Native.WhKeyboardLl, callback, Native.GetModuleHandle(null), 0);
                if (hook == IntPtr.Zero)
                    throw new Core.UserFacingException($"Could not start keyboard monitoring (error {Marshal.GetLastWin32Error()}).");
            }
            else
            {
                Native.UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
            }
        }
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (code >= 0 && (wParam == Native.WmKeyDown || wParam == Native.WmSysKeyDown))
            {
                var data = Marshal.PtrToStructure<Native.KeyboardHookData>(lParam);
                if (data.ExtraInfo != KeyboardInput.Signature)
                {
                    if (VirtualKeys.IsCommitOrCancelKey(data.VkCode))
                    {
                        Post(OnCancelKey);
                    }
                    else if (VirtualKeys.IsTypingKey(data.VkCode) && !NonShiftModifierDown())
                    {
                        var foreground = Native.GetForegroundWindow();
                        if (!Native.IsOwnProcessWindow(foreground))
                        {
                            Post(() => OnTypingKey(foreground));
                        }
                    }
                }
            }
        }
        catch
        {
        }
        return Native.CallNextHookEx(hook, code, wParam, lParam);
    }

    private void OnCancelKey() => TypingCanceled?.Invoke(this, EventArgs.Empty);

    private void OnTypingKey(IntPtr foreground)
    {
        if (!ForegroundInspector.IsAutoTranslateExcludedWindow(foreground))
            TypingDetected?.Invoke(this, EventArgs.Empty);
    }

    private void Post(Action action)
    {
        if (context is not null) context.Post(_ => action(), null);
        else action();
    }

    private static bool NonShiftModifierDown() =>
        IsDown(VirtualKeys.Control) || IsDown(VirtualKeys.Menu) || IsDown(VirtualKeys.LWin) || IsDown(VirtualKeys.RWin);

    private static bool IsDown(int vk) => (Native.GetAsyncKeyState(vk) & 0x8000) != 0;

    public void Dispose() => IsEnabled = false;
}
