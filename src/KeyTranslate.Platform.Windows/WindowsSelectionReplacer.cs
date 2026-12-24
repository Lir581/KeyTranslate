using KeyTranslate.Core;
using KeyTranslate.Core.Platform;

namespace KeyTranslate.Platform.Windows;

internal sealed class WindowsSelectionReplacer(Win32Clipboard clipboard) : ISelectionReplacer
{
    private static readonly TimeSpan CopyTimeout = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan PasteConsumeTimeout = TimeSpan.FromMilliseconds(1100);

    private uint owned;

    public async Task<SelectionResult> ProcessSelectionAsync(
        Func<string, CancellationToken, Task<string>> transform,
        SelectionMode mode,
        CancellationToken ct)
    {
        var window = Native.GetForegroundWindow();
        if (window == IntPtr.Zero || Native.IsOwnProcessWindow(window))
            throw new UserFacingException("Switch to the app containing the text you want to translate.");

        if (mode == SelectionMode.AutoSelectParagraph && ForegroundInspector.IsAutoTranslateExcludedWindow(window))
            return SelectionResult.Skipped;

        if (await ForegroundInspector.IsFocusedElementPasswordAsync(window))
        {
            return mode == SelectionMode.AutoSelectParagraph
                ? SelectionResult.Skipped
                : throw new UserFacingException("Password fields are protected and cannot be translated.");
        }

        await WaitForModifiersReleasedAsync(ct);
        await Task.Delay(50, ct);
        EnsureForeground(window, "Focus changed before selection; translation canceled.");

        if (mode == SelectionMode.AutoSelectParagraph)
        {
            KeyboardInput.Chord(VirtualKeys.Control, VirtualKeys.Up);
            KeyboardInput.Chord(VirtualKeys.Control, VirtualKeys.Shift, VirtualKeys.Down);
            await Task.Delay(100, ct);
            EnsureForeground(window, "Focus changed before text could be copied; translation canceled.");
        }

        var snapshot = await clipboard.SnapshotAsync(ct);
        owned = 0;
        try
        {
            var selected = await CopySelectionAsync(window, ct);
            owned = clipboard.SequenceNumber;

            if (mode == SelectionMode.AutoSelectParagraph && selected.EndsWith('\n'))
            {
                KeyboardInput.Chord(VirtualKeys.Shift, VirtualKeys.Left);
                selected = await CopySelectionAsync(window, ct);
                owned = clipboard.SequenceNumber;
            }

            if (string.IsNullOrWhiteSpace(selected))
                throw new UserFacingException("No selected text found. Select a word or sentence first.");

            var translated = await transform(selected, ct);

            if (mode == SelectionMode.ReadOnlyPopup)
                return new SelectionResult(translated, WasReplaced: false);

            if (Native.GetForegroundWindow() != window)
                return new SelectionResult(translated, WasReplaced: false, "Focus changed while translating");

            if (clipboard.SequenceNumber != owned)
                return new SelectionResult(translated, WasReplaced: false, "Clipboard changed while translating");

            if (await ForegroundInspector.IsFocusedElementPasswordAsync(window))
                return new SelectionResult(translated, WasReplaced: false, "Password field focused");

            try
            {
                var (consumed, finalOwned) = await clipboard.PasteWithDelayedRenderingAsync(
                    translated,
                    () =>
                    {
                        EnsureForeground(window, "Focus changed right before paste");
                        KeyboardInput.Chord(VirtualKeys.Control, VirtualKeys.V);
                    },
                    PasteConsumeTimeout,
                    ct);
                owned = finalOwned;

                return consumed
                    ? new SelectionResult(translated, WasReplaced: true)
                    : new SelectionResult(translated, WasReplaced: false, "Read-only field (copy from popup)");
            }
            catch (UserFacingException e)
            {
                if (clipboard.IsCurrentOwner) owned = clipboard.SequenceNumber;
                return new SelectionResult(translated, WasReplaced: false, e.Message);
            }
        }
        finally
        {
            if ((owned != 0 && clipboard.SequenceNumber == owned) || clipboard.IsCurrentOwner)
            {
                try { await clipboard.RestoreAsync(snapshot, CancellationToken.None); }
                catch (UserFacingException) { }
            }
        }
    }

    private async Task<string> CopySelectionAsync(IntPtr window, CancellationToken ct)
    {
        await clipboard.ClearAsync(ct);
        var cleared = clipboard.SequenceNumber;
        owned = cleared;
        EnsureForeground(window, "Focus changed before text could be copied; translation canceled.");
        KeyboardInput.Chord(VirtualKeys.Control, VirtualKeys.C);

        var deadline = DateTime.UtcNow + CopyTimeout;
        while (DateTime.UtcNow < deadline)
        {
            await Task.Delay(20, ct);
            if (clipboard.SequenceNumber == cleared) continue;
            var text = await clipboard.GetTextAsync(ct);
            owned = clipboard.SequenceNumber;
            if (!string.IsNullOrEmpty(text)) return text;
        }
        EnsureForeground(window, "Focus changed before text could be copied; translation canceled.");
        return "";
    }

    private static async Task WaitForModifiersReleasedAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 40 && KeyboardInput.AnyModifierDown(); attempt++)
            await Task.Delay(25, ct);
        if (KeyboardInput.AnyModifierDown())
            throw new UserFacingException("Release Ctrl/Alt/Shift/Win and try again.");
    }

    private static void EnsureForeground(IntPtr window, string message)
    {
        if (Native.GetForegroundWindow() != window) throw new UserFacingException(message);
    }
}
