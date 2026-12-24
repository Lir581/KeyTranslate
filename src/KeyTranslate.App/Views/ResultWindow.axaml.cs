using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using KeyTranslate.Core;

namespace KeyTranslate.App.Views;

public partial class ResultWindow : Window
{
    private UiStrings strings = UiStrings.English;

    public ResultWindow()
    {
        InitializeComponent();
        CopyButton.Click += async (_, _) => await CopyCurrentTextAsync();
        CloseButton.Click += (_, _) => Hide();
        TopCloseButton.Click += (_, _) => Hide();
    }

    public bool AllowClose { get; set; }

    public void Present(TranslationPopup popup, UiLanguage language)
    {
        strings = UiStrings.For(language);
        SubtitleBlock.Text = popup.Subtitle;
        TranslationBox.Text = popup.TranslatedText;
        CopyLabel.Text = strings.CopyTranslation;
        CloseButton.Content = strings.CloseEsc;

        PositionNearCursorIfPossible();
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        CopyButton.Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    private async Task CopyCurrentTextAsync()
    {
        if (Clipboard is null) return;
        await Clipboard.SetTextAsync(TranslationBox.Text ?? "");
        CopyLabel.Text = strings.Copied;
    }

    private void PositionNearCursorIfPossible()
    {
        if (!OperatingSystem.IsWindows() || !GetCursorPos(out var cursor)) return;
        var point = new PixelPoint(cursor.X, cursor.Y);
        var screen = Screens.ScreenFromPoint(point) ?? Screens.Primary;
        if (screen is null) return;

        var scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
        var boxWidth = (int)(480 * scale);
        var boxHeight = (int)(260 * scale);
        var area = screen.WorkingArea;

        var x = Math.Clamp(cursor.X + 16, area.X + 8, Math.Max(area.X + 8, area.Right - boxWidth - 8));
        var y = Math.Clamp(cursor.Y + 20, area.Y + 8, Math.Max(area.Y + 8, area.Bottom - boxHeight - 8));
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = new PixelPoint(x, y);
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Win32Point point);

    [StructLayout(LayoutKind.Sequential)]
    private struct Win32Point
    {
        public int X;
        public int Y;
    }
}
