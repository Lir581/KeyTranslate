using System.Runtime.InteropServices;
using System.Text;

namespace KeyTranslate.Platform.Windows;

internal static class ForegroundInspector
{
    private const int UiaIsPasswordPropertyId = 30019;

    private static readonly HashSet<string> AutoTranslateExcludedProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "cmd", "powershell", "pwsh", "windowsterminal", "wt", "conhost", "openconsole",
        "mintty", "alacritty", "wezterm-gui", "kitty", "hyper", "tabby", "putty", "wsl", "bash",
        "excel", "scalc",
        "code", "code - insiders", "cursor", "windsurf", "antigravity", "devenv", "rider64",
        "idea64", "pycharm64", "webstorm64", "clion64", "goland64", "rustrover64", "phpstorm64",
        "sublime_text", "notepad++", "zed",
        "keepass", "keepassxc", "1password", "bitwarden", "mstsc", "vmconnect", "vmware", "virtualboxvm",
    };

    private static readonly HashSet<string> TerminalWindowClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ConsoleWindowClass",
        "CASCADIA_HOSTING_WINDOW_CLASS",
        "mintty",
        "VirtualConsoleClass",
    };

    public static bool IsAutoTranslateExcludedProcessName(string? processName) =>
        !string.IsNullOrWhiteSpace(processName) && AutoTranslateExcludedProcesses.Contains(processName);

    public static bool IsAutoTranslateExcludedWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return true;

        var className = GetWindowClassName(hwnd);
        if (TerminalWindowClasses.Contains(className)) return true;

        var processName = GetProcessName(hwnd);
        return IsAutoTranslateExcludedProcessName(processName);
    }

    public static string? GetProcessName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return null;
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == 0) return null;

        var process = Native.OpenProcess(Native.ProcessQueryLimitedInformation, false, pid);
        if (process == IntPtr.Zero) return null;
        try
        {
            var buffer = new StringBuilder(512);
            var size = (uint)buffer.Capacity;
            if (!Native.QueryFullProcessImageName(process, 0, buffer, ref size) || size == 0) return null;
            return Path.GetFileNameWithoutExtension(buffer.ToString(0, (int)size));
        }
        finally
        {
            Native.CloseHandle(process);
        }
    }

    public static IntPtr GetFocusedControl(IntPtr foregroundWindow)
    {
        if (foregroundWindow == IntPtr.Zero) return IntPtr.Zero;
        var threadId = Native.GetWindowThreadProcessId(foregroundWindow, out _);
        var info = new Native.GuiThreadInfo { CbSize = (uint)Marshal.SizeOf<Native.GuiThreadInfo>() };
        return threadId != 0 && Native.GetGUIThreadInfo(threadId, ref info) && info.HwndFocus != IntPtr.Zero
            ? info.HwndFocus
            : foregroundWindow;
    }

    public static bool IsWin32PasswordWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        var className = GetWindowClassName(hwnd);
        if (className.Contains("Edit", StringComparison.OrdinalIgnoreCase))
        {
            var style = Native.GetWindowLongPtr(hwnd, Native.GwlStyle).ToInt64();
            if ((style & Native.EsPassword) != 0) return true;
        }

        var ok = Native.SendMessageTimeout(hwnd, Native.EmGetPasswordChar, IntPtr.Zero, IntPtr.Zero, Native.SmtoAbortIfHung, 60, out var passwordChar);
        return ok != IntPtr.Zero && passwordChar != IntPtr.Zero && className.Contains("Edit", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<bool> IsFocusedElementPasswordAsync(IntPtr foregroundWindow)
    {
        var focused = GetFocusedControl(foregroundWindow);
        if (IsWin32PasswordWindow(focused)) return true;

        try
        {
            return await Task.Run(ProbeUiaFocusedIsPassword).WaitAsync(TimeSpan.FromMilliseconds(350));
        }
        catch
        {
            return false;
        }
    }

    internal static bool ProbeUiaFocusedIsPassword()
    {
        IUIAutomation? automation = null;
        IUIAutomationElement? element = null;
        try
        {
            var clsid = new Guid("FF48DBA4-60EF-4201-AA87-54103EEF594E");
            var type = Type.GetTypeFromCLSID(clsid, throwOnError: false);
            if (type is null) return false;
            automation = Activator.CreateInstance(type) as IUIAutomation;
            if (automation is null) return false;

            if (automation.GetFocusedElement(out element) != 0 || element is null) return false;
            if (element.GetCurrentPropertyValue(UiaIsPasswordPropertyId, out var value) != 0) return false;
            return value is true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (element is not null && Marshal.IsComObject(element)) Marshal.ReleaseComObject(element);
            if (automation is not null && Marshal.IsComObject(automation)) Marshal.ReleaseComObject(automation);
        }
    }

    private static string GetWindowClassName(IntPtr hwnd)
    {
        var buffer = new StringBuilder(128);
        var len = Native.GetClassName(hwnd, buffer, buffer.Capacity);
        return len > 0 ? buffer.ToString(0, len) : "";
    }

    [ComImport, Guid("30CBE57D-D9D0-452A-AB13-7AC5AC4825EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomation
    {
        [PreserveSig] int CompareElements(IntPtr el1, IntPtr el2, out int areSame);
        [PreserveSig] int CompareRuntimeIds(IntPtr runtimeId1, IntPtr runtimeId2, out int areSame);
        [PreserveSig] int GetRootElement(out IntPtr root);
        [PreserveSig] int ElementFromHandle(IntPtr hwnd, out IntPtr element);
        [PreserveSig] int ElementFromPoint(long pt, out IntPtr element);
        [PreserveSig] int GetFocusedElement([MarshalAs(UnmanagedType.Interface)] out IUIAutomationElement? element);
    }

    [ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationElement
    {
        [PreserveSig] int SetFocus();
        [PreserveSig] int GetRuntimeId(out IntPtr runtimeId);
        [PreserveSig] int FindFirst(int scope, IntPtr condition, out IntPtr found);
        [PreserveSig] int FindAll(int scope, IntPtr condition, out IntPtr found);
        [PreserveSig] int FindFirstBuildCache(int scope, IntPtr condition, IntPtr cacheRequest, out IntPtr found);
        [PreserveSig] int FindAllBuildCache(int scope, IntPtr condition, IntPtr cacheRequest, out IntPtr found);
        [PreserveSig] int BuildUpdatedCache(IntPtr cacheRequest, out IntPtr updatedElement);
        [PreserveSig] int GetCurrentPropertyValue(int propertyId, [MarshalAs(UnmanagedType.Struct)] out object? retVal);
    }
}
