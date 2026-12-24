using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using KeyTranslate.Core;
using KeyTranslate.Core.Platform;
using KeyTranslate.Platform.Windows;

namespace KeyTranslate.Core.Tests;

[SupportedOSPlatform("windows")]
public class WindowsPlatformTests
{
    [Theory]
    [InlineData("A", 0x41u)]
    [InlineData("9", 0x39u)]
    [InlineData("F1", 0x70u)]
    [InlineData("F8", 0x77u)]
    [InlineData("F24", 0x87u)]
    [InlineData("Space", 0x20u)]
    [InlineData("Delete", 0x2Eu)]
    [InlineData("PageUp", 0x21u)]
    public void VirtualKeys_maps_names_to_win32_codes(string name, uint expectedVk)
    {
        Assert.Equal(expectedVk, VirtualKeys.FromKeyName(name));
    }

    [Fact]
    public void VirtualKeys_maps_modifier_flags()
    {
        var mods = HotkeyModifiers.Alt | HotkeyModifiers.Ctrl | HotkeyModifiers.Shift | HotkeyModifiers.Win;
        Assert.Equal(0x000Fu, VirtualKeys.FromModifiers(mods));
    }

    [Fact]
    public void VirtualKeys_separates_typing_keys_from_Enter_Tab_and_Esc()
    {
        Assert.True(VirtualKeys.IsTypingKey('A'));
        Assert.True(VirtualKeys.IsTypingKey(VirtualKeys.Space));
        Assert.True(VirtualKeys.IsTypingKey(VirtualKeys.Backspace));
        Assert.True(VirtualKeys.IsTypingKey(VirtualKeys.Delete));

        Assert.False(VirtualKeys.IsTypingKey(VirtualKeys.Enter));
        Assert.False(VirtualKeys.IsTypingKey(VirtualKeys.Escape));
        Assert.False(VirtualKeys.IsTypingKey(VirtualKeys.Tab));
        Assert.True(VirtualKeys.IsCommitOrCancelKey(VirtualKeys.Enter));
        Assert.True(VirtualKeys.IsCommitOrCancelKey(VirtualKeys.Escape));
    }

    [Theory]
    [InlineData("cmd", true)]
    [InlineData("powershell", true)]
    [InlineData("pwsh", true)]
    [InlineData("WindowsTerminal", true)]
    [InlineData("EXCEL", true)]
    [InlineData("Code", true)]
    [InlineData("devenv", true)]
    [InlineData("keepassxc", true)]
    [InlineData("notepad", false)]
    [InlineData("Telegram", false)]
    [InlineData("Discord", false)]
    [InlineData("chrome", false)]
    public void ForegroundInspector_filters_excluded_processes_for_auto_translate(string process, bool expectedExcluded)
    {
        Assert.Equal(expectedExcluded, ForegroundInspector.IsAutoTranslateExcludedProcessName(process));
    }

    [Fact]
    public void ForegroundInspector_detects_win32_password_edit_and_probes_uia_safely()
    {
        if (!OperatingSystem.IsWindows()) return;

        const uint wsChild = 0x40000000;
        var instance = Native.GetModuleHandle(null);
        using var parent = new MessageWindow();

        var normalEdit = Native.CreateWindowEx(0, "EDIT", "", wsChild, 0, 0, 100, 20, parent.Handle, IntPtr.Zero, instance, IntPtr.Zero);
        var passwordEdit = Native.CreateWindowEx(0, "EDIT", "", wsChild | Native.EsPassword, 0, 0, 100, 20, parent.Handle, IntPtr.Zero, instance, IntPtr.Zero);
        try
        {
            Assert.NotEqual(IntPtr.Zero, normalEdit);
            Assert.NotEqual(IntPtr.Zero, passwordEdit);
            Assert.False(ForegroundInspector.IsWin32PasswordWindow(normalEdit));
            Assert.True(ForegroundInspector.IsWin32PasswordWindow(passwordEdit));

            _ = ForegroundInspector.ProbeUiaFocusedIsPassword();
        }
        finally
        {
            if (passwordEdit != IntPtr.Zero) Native.DestroyWindow(passwordEdit);
            if (normalEdit != IntPtr.Zero) Native.DestroyWindow(normalEdit);
        }
    }

    [Fact]
    [Trait("Category", "WindowsDesktop")]
    public void SecretStore_round_trips_and_deletes_credential()
    {
        if (!OperatingSystem.IsWindows()) return;

        var store = new WindowsSecretStore();
        var keyName = "UnitTest." + Guid.NewGuid().ToString("N");
        try
        {
            Assert.Equal("", store.Read(keyName));

            store.Write(keyName, "  secret_token_123  ");
            Assert.Equal("secret_token_123", store.Read(keyName));

            store.Write(keyName, "updated_token_456");
            Assert.Equal("updated_token_456", store.Read(keyName));

            store.Write(keyName, "");
            Assert.Equal("", store.Read(keyName));
        }
        finally
        {
            store.Write(keyName, "");
        }
    }

    [Fact]
    [Trait("Category", "WindowsDesktop")]
    public void MessageWindow_and_HotkeyService_register_and_unregister_cleanly()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var window = new MessageWindow();
        Assert.NotEqual(IntPtr.Zero, window.Handle);

        using var hotkeys = new WindowsHotkeyService(window);
        var map = new Dictionary<HotkeyAction, Hotkey>
        {
            [HotkeyAction.Translate] = Hotkey.Parse("Ctrl+Alt+Shift+F22"),
            [HotkeyAction.ShowTranslation] = Hotkey.Parse("Ctrl+Alt+Shift+F23"),
            [HotkeyAction.ToggleAutoTranslate] = Hotkey.Parse("Ctrl+Alt+Shift+F24"),
        };

        var errors = hotkeys.Register(map);
        Assert.Empty(errors);

        hotkeys.UnregisterAll();
    }

    [Fact]
    [Trait("Category", "WindowsDesktop")]
    public async Task Win32Clipboard_snapshots_and_restores_text_and_custom_binary_formats()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var window = new MessageWindow();
        using var clipboard = new Win32Clipboard(window);
        var ct = TestContext.Current.CancellationToken;

        var userBackup = await clipboard.SnapshotAsync(ct);
        try
        {
            var customFormat = RegisterClipboardFormat("KeyTranslate.TestBinaryFormat");
            Assert.NotEqual(0u, customFormat);
            var binaryPayload = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF, 0x42 };

            await clipboard.SetTextAsync("Original text — Привіт!", ct);
            PutCustomFormat(window.Handle, customFormat, binaryPayload);

            var snapshot = await clipboard.SnapshotAsync(ct);
            Assert.Contains(snapshot, item => item.Format == customFormat);

            await clipboard.SetTextAsync("Translated replacement", ct);
            Assert.Equal("Translated replacement", await clipboard.GetTextAsync(ct));
            Assert.False(Native.IsClipboardFormatAvailable(customFormat));

            await clipboard.RestoreAsync(snapshot, ct);
            Assert.Equal("Original text — Привіт!", await clipboard.GetTextAsync(ct));
            Assert.Equal(binaryPayload, ReadCustomFormat(window.Handle, customFormat));
        }
        finally
        {
            await clipboard.RestoreAsync(userBackup, CancellationToken.None);
        }
    }

    [Fact]
    [Trait("Category", "WindowsDesktop")]
    public async Task Win32Clipboard_delayed_rendering_detects_consumption_and_timeout()
    {
        if (!OperatingSystem.IsWindows()) return;

        var ct = TestContext.Current.CancellationToken;

        var ready = new TaskCompletionSource<(MessageWindow Window, Win32Clipboard Clipboard)>();
        uint pumpThreadId = 0;
        var pumpThread = new Thread(() =>
        {
            pumpThreadId = GetCurrentThreadId();
            using var win = new MessageWindow();
            using var cb = new Win32Clipboard(win);
            ready.SetResult((win, cb));
            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        })
        { IsBackground = true };
        pumpThread.SetApartmentState(ApartmentState.STA);
        pumpThread.Start();

        var (_, clipboard) = await ready.Task;
        var userBackup = await clipboard.SnapshotAsync(ct);
        try
        {
            string? readByTarget = null;
            var (consumed, _) = await clipboard.PasteWithDelayedRenderingAsync(
                "Відкладений рендеринг працює",
                () => _ = Task.Run(async () =>
                {
                    await Task.Delay(40);
                    readByTarget = ReadUnicodeTextAsExternalApp();
                }),
                TimeSpan.FromMilliseconds(800),
                ct);

            Assert.True(consumed);
            Assert.Equal("Відкладений рендеринг працює", readByTarget);

            var (notConsumed, _) = await clipboard.PasteWithDelayedRenderingAsync(
                "Unconsumed text",
                () => { },
                TimeSpan.FromMilliseconds(180),
                ct);

            Assert.False(notConsumed);
        }
        finally
        {
            await clipboard.RestoreAsync(userBackup, CancellationToken.None);
            if (pumpThreadId != 0) PostThreadMessage(pumpThreadId, 0x0012, IntPtr.Zero, IntPtr.Zero);
            pumpThread.Join(TimeSpan.FromSeconds(2));
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterClipboardFormat(string format);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out Win32Msg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref Win32Msg lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref Win32Msg lpMsg);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    private struct Win32Msg
    {
        public IntPtr Hwnd;
        public uint Message;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public int PtX;
        public int PtY;
    }

    private static void PutCustomFormat(IntPtr owner, uint format, byte[] data)
    {
        Assert.True(Native.OpenClipboard(owner));
        try
        {
            var mem = Native.GlobalAlloc(0x0002, (UIntPtr)data.Length);
            var ptr = Native.GlobalLock(mem);
            Marshal.Copy(data, 0, ptr, data.Length);
            Native.GlobalUnlock(mem);
            Assert.NotEqual(IntPtr.Zero, Native.SetClipboardData(format, mem));
        }
        finally { Native.CloseClipboard(); }
    }

    private static string? ReadUnicodeTextAsExternalApp()
    {
        for (var i = 0; i < 10; i++)
        {
            if (Native.OpenClipboard(IntPtr.Zero))
            {
                try
                {
                    var handle = Native.GetClipboardData(13);
                    if (handle == IntPtr.Zero) return null;
                    var ptr = Native.GlobalLock(handle);
                    if (ptr == IntPtr.Zero) return null;
                    try { return Marshal.PtrToStringUni(ptr); }
                    finally { Native.GlobalUnlock(handle); }
                }
                finally { Native.CloseClipboard(); }
            }
            Thread.Sleep(20);
        }
        return null;
    }

    private static byte[] ReadCustomFormat(IntPtr owner, uint format)
    {
        Assert.True(Native.OpenClipboard(owner));
        try
        {
            var handle = Native.GetClipboardData(format);
            Assert.NotEqual(IntPtr.Zero, handle);
            var size = (int)(ulong)Native.GlobalSize(handle);
            var ptr = Native.GlobalLock(handle);
            try
            {
                var result = new byte[size];
                Marshal.Copy(ptr, result, 0, size);
                return result;
            }
            finally { Native.GlobalUnlock(handle); }
        }
        finally { Native.CloseClipboard(); }
    }
}
