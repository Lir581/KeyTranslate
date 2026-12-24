using System.ComponentModel;
using System.Runtime.InteropServices;

namespace KeyTranslate.Platform.Windows;

internal sealed class MessageWindow : IDisposable
{
    private readonly Native.WndProc wndProc;
    private readonly string className = "KeyTranslate.MessageWindow." + Guid.NewGuid().ToString("N");
    private readonly IntPtr instance = Native.GetModuleHandle(null);

    public IntPtr Handle { get; private set; }

    public event Func<uint, IntPtr, IntPtr, bool>? MessageReceived;

    public MessageWindow()
    {
        wndProc = WindowProcedure;
        var windowClass = new Native.WndClassEx
        {
            Size = (uint)Marshal.SizeOf<Native.WndClassEx>(),
            WndProc = Marshal.GetFunctionPointerForDelegate(wndProc),
            Instance = instance,
            ClassName = className,
        };
        if (Native.RegisterClassEx(ref windowClass) == 0) throw new Win32Exception(Marshal.GetLastWin32Error(), "RegisterClassEx failed");

        Handle = Native.CreateWindowEx(0, className, "KeyTranslate", 0, 0, 0, 0, 0, Native.HwndMessage, IntPtr.Zero, instance, IntPtr.Zero);
        if (Handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateWindowEx failed");
    }

    private IntPtr WindowProcedure(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (MessageReceived?.Invoke(message, wParam, lParam) == true) return IntPtr.Zero;
        }
        catch
        {
        }
        return Native.DefWindowProc(hwnd, message, wParam, lParam);
    }

    public void Dispose()
    {
        if (Handle == IntPtr.Zero) return;
        Native.DestroyWindow(Handle);
        Native.UnregisterClass(className, instance);
        Handle = IntPtr.Zero;
    }
}
