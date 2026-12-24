using System.Runtime.InteropServices;
using System.Text;
using KeyTranslate.Core;

namespace KeyTranslate.Platform.Windows;

internal sealed class Win32Clipboard : IDisposable
{
    private const uint CfUnicodeText = 13;
    private const uint GmemMoveable = 0x0002;
    private const long MaxSingleFormatBytes = 16 * 1024 * 1024;

    private static readonly uint CfExcludeFromMonitor = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint CfCanIncludeInHistory = Native.RegisterClipboardFormat("CanIncludeInClipboardHistory");
    private static readonly uint CfCanUploadToCloud = Native.RegisterClipboardFormat("CanUploadToCloudClipboard");

    private static readonly HashSet<uint> NonGlobalFormats = [2, 3, 9, 14, 0x80, 0x82, 0x83, 0x8E];

    private static readonly HashSet<string> ExcludedFormatNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "DataObject",
        "Ole Private Data",
        "ObjectLink",
        "OwnerLink",
    };

    private readonly MessageWindow window;
    private string? delayedText;
    private TaskCompletionSource<bool>? renderedTcs;
    private uint lastRenderedSequence;

    public Win32Clipboard(MessageWindow window)
    {
        this.window = window;
        window.MessageReceived += OnWindowMessage;
    }

    public IntPtr OwnerHandle => window.Handle;
    public uint SequenceNumber => Native.GetClipboardSequenceNumber();
    public bool IsCurrentOwner => Native.GetClipboardOwner() == window.Handle;

    private bool OnWindowMessage(uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == Native.WmRenderFormat && (uint)wParam.ToInt64() == CfUnicodeText && delayedText is { } text)
        {
            var bytes = new byte[(text.Length + 1) * 2];
            Encoding.Unicode.GetBytes(text, 0, text.Length, bytes, 0);
            if (SetGlobal(CfUnicodeText, bytes))
            {
                lastRenderedSequence = Native.GetClipboardSequenceNumber();
                renderedTcs?.TrySetResult(true);
            }
            else
            {
                renderedTcs?.TrySetResult(false);
            }
            return true;
        }

        if (message == Native.WmRenderAllFormats)
        {
            return true;
        }

        return false;
    }

    public async Task<IReadOnlyList<(uint Format, byte[] Data)>> SnapshotAsync(CancellationToken ct)
    {
        using var session = await OpenAsync(ct);
        var items = new List<(uint, byte[])>();
        var nameBuffer = new StringBuilder(128);
        for (var format = Native.EnumClipboardFormats(0); format != 0; format = Native.EnumClipboardFormats(format))
        {
            if (NonGlobalFormats.Contains(format) || format is >= 0x0200 and <= 0x03FF) continue;
            if (format >= 0xC000)
            {
                nameBuffer.Clear();
                var len = Native.GetClipboardFormatName(format, nameBuffer, nameBuffer.Capacity);
                if (len > 0 && ExcludedFormatNames.Contains(nameBuffer.ToString(0, len))) continue;
            }
            var handle = Native.GetClipboardData(format);
            if (handle == IntPtr.Zero) continue;
            var size = (long)(ulong)Native.GlobalSize(handle);
            if (size <= 0 || size > MaxSingleFormatBytes) continue;
            var pointer = Native.GlobalLock(handle);
            if (pointer == IntPtr.Zero) continue;
            try
            {
                var data = new byte[size];
                Marshal.Copy(pointer, data, 0, (int)size);
                items.Add((format, data));
            }
            finally { Native.GlobalUnlock(handle); }
        }
        return items;
    }

    public async Task RestoreAsync(IReadOnlyList<(uint Format, byte[] Data)> snapshot, CancellationToken ct)
    {
        using var session = await OpenAsync(ct);
        Native.EmptyClipboard();
        foreach (var (format, data) in snapshot) SetGlobal(format, data);
    }

    public async Task ClearAsync(CancellationToken ct)
    {
        using var session = await OpenAsync(ct);
        Native.EmptyClipboard();
    }

    public async Task<string?> GetTextAsync(CancellationToken ct)
    {
        using var session = await OpenAsync(ct);
        if (!Native.IsClipboardFormatAvailable(CfUnicodeText)) return null;
        var handle = Native.GetClipboardData(CfUnicodeText);
        if (handle == IntPtr.Zero) return null;
        var pointer = Native.GlobalLock(handle);
        if (pointer == IntPtr.Zero) return null;
        try { return Marshal.PtrToStringUni(pointer); }
        finally { Native.GlobalUnlock(handle); }
    }

    public async Task SetTextAsync(string text, CancellationToken ct)
    {
        using var session = await OpenAsync(ct);
        Native.EmptyClipboard();
        SetEphemeralMarkers();
        var bytes = new byte[(text.Length + 1) * 2];
        Encoding.Unicode.GetBytes(text, 0, text.Length, bytes, 0);
        if (!SetGlobal(CfUnicodeText, bytes)) throw new UserFacingException("Could not put the translation on the clipboard.");
    }

    public async Task<(bool Consumed, uint OwnedSequence)> PasteWithDelayedRenderingAsync(
        string text,
        Action triggerPaste,
        TimeSpan timeout,
        CancellationToken ct)
    {
        delayedText = text;
        lastRenderedSequence = 0;
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        renderedTcs = tcs;

        uint armedSequence;
        try
        {
            using (await OpenAsync(ct))
            {
                if (!Native.EmptyClipboard())
                    throw new UserFacingException("Could not prepare the clipboard for pasting.");

                SetEphemeralMarkers();

                Native.SetClipboardData(CfUnicodeText, IntPtr.Zero);
                if (Native.GetClipboardOwner() != window.Handle)
                    throw new UserFacingException("Could not acquire clipboard ownership for pasting.");

                armedSequence = Native.GetClipboardSequenceNumber();
            }

            triggerPaste();

            using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var completed = await Task.WhenAny(tcs.Task, Task.Delay(timeout, delayCts.Token));
            if (completed == tcs.Task)
            {
                delayCts.Cancel();
                var consumed = await tcs.Task;
                if (consumed)
                {
                    await Task.Delay(80, CancellationToken.None);
                }
                var finalSeq = lastRenderedSequence != 0 ? lastRenderedSequence : armedSequence;
                return (consumed, finalSeq);
            }

            ct.ThrowIfCancellationRequested();
            return (false, armedSequence);
        }
        finally
        {
            delayedText = null;
            renderedTcs = null;
        }
    }

    private static void SetEphemeralMarkers()
    {
        Span<byte> zero = [0, 0, 0, 0];
        Span<byte> one = [1, 0, 0, 0];
        if (CfExcludeFromMonitor != 0) SetGlobal(CfExcludeFromMonitor, one.ToArray());
        if (CfCanIncludeInHistory != 0) SetGlobal(CfCanIncludeInHistory, zero.ToArray());
        if (CfCanUploadToCloud != 0) SetGlobal(CfCanUploadToCloud, zero.ToArray());
    }

    private static bool SetGlobal(uint format, byte[] data)
    {
        var memory = Native.GlobalAlloc(GmemMoveable, (UIntPtr)Math.Max(1, data.Length));
        if (memory == IntPtr.Zero) return false;
        var pointer = Native.GlobalLock(memory);
        if (pointer == IntPtr.Zero) { Native.GlobalFree(memory); return false; }
        Marshal.Copy(data, 0, pointer, data.Length);
        Native.GlobalUnlock(memory);
        if (Native.SetClipboardData(format, memory) != IntPtr.Zero) return true;
        Native.GlobalFree(memory);
        return false;
    }

    private async Task<IDisposable> OpenAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 15; attempt++)
        {
            if (Native.OpenClipboard(window.Handle)) return new Session();
            await Task.Delay(30, ct);
        }
        throw new UserFacingException("The clipboard is busy (another app is using it). Try again.");
    }

    public void Dispose()
    {
        window.MessageReceived -= OnWindowMessage;
    }

    private sealed class Session : IDisposable
    {
        public void Dispose() => Native.CloseClipboard();
    }
}
