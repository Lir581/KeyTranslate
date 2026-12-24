using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using KeyTranslate.Core;

namespace KeyTranslate.App.Views.Controls;

public sealed class HotkeyBox : UserControl
{
    public static readonly StyledProperty<string> HotkeyTextProperty =
        AvaloniaProperty.Register<HotkeyBox, string>(nameof(HotkeyText), "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> PlaceholderProperty =
        AvaloniaProperty.Register<HotkeyBox, string>(nameof(Placeholder), "Click to set");

    public static readonly StyledProperty<bool> AllowClearProperty =
        AvaloniaProperty.Register<HotkeyBox, bool>(nameof(AllowClear), false);

    public static readonly StyledProperty<UiStrings> StringsProperty =
        AvaloniaProperty.Register<HotkeyBox, UiStrings>(nameof(Strings), UiStrings.English);

    private static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas, Courier New, monospace");
    private static int activeRecorders;

    public static event Action<bool>? RecordingActiveChanged;

    private readonly Border border;
    private readonly TextBlock label;
    private readonly PathIcon keyboardIcon;
    private readonly Button clearButton;
    private bool recording;
    private bool pointerOver;
    private string? transientHint;

    public HotkeyBox()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Hand);

        label = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        keyboardIcon = new PathIcon
        {
            Width = 14,
            Height = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
        };

        clearButton = new Button
        {
            Content = "×",
            FontSize = 13,
            Padding = new Thickness(5, 0),
            MinWidth = 20,
            Height = 20,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
            IsVisible = false,
        };
        clearButton.Click += (_, e) =>
        {
            e.Handled = true;
            HotkeyText = "";
            StopRecording();
        };

        var rightIcons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2,
        };
        rightIcons.Children.Add(clearButton);
        rightIcons.Children.Add(keyboardIcon);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        grid.Children.Add(label);
        Grid.SetColumn(rightIcons, 1);
        grid.Children.Add(rightIcons);

        border = new Border
        {
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 7),
            MinHeight = 36,
            Child = grid,
        };

        Content = border;
        ActualThemeVariantChanged += (_, _) => UpdateVisual();
        AttachedToVisualTree += (_, _) =>
        {
            if (keyboardIcon.Data is null && this.TryFindResource("KtIconKeyboard", out var geom) && geom is Geometry g)
                keyboardIcon.Data = g;
            UpdateVisual();
        };
        UpdateVisual();
    }

    public string HotkeyText
    {
        get => GetValue(HotkeyTextProperty);
        set => SetValue(HotkeyTextProperty, value);
    }

    public string Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public bool AllowClear
    {
        get => GetValue(AllowClearProperty);
        set => SetValue(AllowClearProperty, value);
    }

    public UiStrings Strings
    {
        get => GetValue(StringsProperty);
        set => SetValue(StringsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HotkeyTextProperty
            || change.Property == PlaceholderProperty
            || change.Property == AllowClearProperty
            || change.Property == StringsProperty)
        {
            UpdateVisual();
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        pointerOver = true;
        UpdateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        pointerOver = false;
        UpdateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus();
        StartRecording();
        e.Handled = true;
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        StopRecording();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopRecording();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!recording)
        {
            if (e.Key is Key.Enter or Key.Space)
            {
                StartRecording();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
            return;
        }

        if (e.Key == Key.Escape)
        {
            StopRecording();
            e.Handled = true;
            return;
        }

        if (AllowClear && e.Key == Key.Back && e.KeyModifiers == KeyModifiers.None)
        {
            HotkeyText = "";
            StopRecording();
            e.Handled = true;
            return;
        }

        if (IsModifierOnly(e.Key))
        {
            e.Handled = true;
            return;
        }

        var keyName = MapKeyName(e.Key);
        if (keyName is null)
        {
            transientHint = Strings.UnsupportedKeyHint;
            UpdateVisual();
            e.Handled = true;
            return;
        }

        var modifiers = HotkeyModifiers.None;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) modifiers |= HotkeyModifiers.Ctrl;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt)) modifiers |= HotkeyModifiers.Alt;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) modifiers |= HotkeyModifiers.Shift;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Meta)) modifiers |= HotkeyModifiers.Win;

        var candidate = new Hotkey(modifiers, keyName).ToString();
        if (Hotkey.TryParse(candidate, out var valid, out _))
        {
            HotkeyText = valid.ToString();
            StopRecording();
        }
        else
        {
            transientHint = Strings.HoldModifierHint;
            UpdateVisual();
        }

        e.Handled = true;
    }

    private void StartRecording()
    {
        transientHint = null;
        if (!recording)
        {
            recording = true;
            if (++activeRecorders == 1) RecordingActiveChanged?.Invoke(true);
        }
        UpdateVisual();
    }

    private void StopRecording()
    {
        transientHint = null;
        if (recording)
        {
            recording = false;
            if (activeRecorders > 0 && --activeRecorders == 0) RecordingActiveChanged?.Invoke(false);
        }
        UpdateVisual();
    }

    private IBrush BrushOr(string key, Color fallback)
    {
        if (this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush)
            return brush;
        return new SolidColorBrush(fallback);
    }

    private void UpdateVisual()
    {
        var surfaceLowest = BrushOr("KtSurfaceLowestBrush", Colors.White);
        var recordingBg = BrushOr("KtRecordingBgBrush", Color.FromRgb(255, 233, 230));
        var outlineVariant = BrushOr("KtOutlineVariantBrush", Color.FromRgb(228, 190, 185));
        var primary = BrushOr("KtPrimaryBrush", Color.FromRgb(147, 0, 11));
        var onSurface = BrushOr("KtOnSurfaceBrush", Color.FromRgb(39, 24, 22));
        var onSurfaceVariant = BrushOr("KtOnSurfaceVariantBrush", Color.FromRgb(91, 64, 61));

        border.Background = recording ? recordingBg : surfaceLowest;
        border.BorderBrush = recording || pointerOver ? primary : outlineVariant;
        keyboardIcon.Foreground = recording ? primary : onSurfaceVariant;
        clearButton.Foreground = onSurfaceVariant;

        if (recording)
        {
            label.Text = transientHint ?? (AllowClear ? Strings.PressKeysClearPrompt : Strings.PressKeysPrompt);
            label.FontFamily = FontFamily.Default;
            label.FontSize = 11.5;
            label.FontWeight = FontWeight.SemiBold;
            label.Foreground = primary;
            clearButton.IsVisible = false;
            keyboardIcon.IsVisible = false;
        }
        else if (string.IsNullOrWhiteSpace(HotkeyText))
        {
            label.Text = Placeholder;
            label.FontFamily = FontFamily.Default;
            label.FontSize = 12;
            label.FontWeight = FontWeight.Normal;
            label.Foreground = onSurfaceVariant;
            clearButton.IsVisible = false;
            keyboardIcon.IsVisible = true;
        }
        else
        {
            label.Text = HotkeyText;
            label.FontFamily = MonoFont;
            label.FontSize = 12;
            label.FontWeight = FontWeight.SemiBold;
            label.Foreground = onSurface;
            clearButton.IsVisible = AllowClear;
            keyboardIcon.IsVisible = true;
        }
    }

    private static bool IsModifierOnly(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin;

    private static string? MapKeyName(Key key) => key switch
    {
        >= Key.A and <= Key.Z => ((char)('A' + (key - Key.A))).ToString(),
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => ((char)('0' + (key - Key.NumPad0))).ToString(),
        >= Key.F1 and <= Key.F24 => $"F{1 + (key - Key.F1)}",
        Key.Space => "Space",
        Key.Insert => "Insert",
        Key.Delete => "Delete",
        Key.Home => "Home",
        Key.End => "End",
        Key.PageUp => "PageUp",
        Key.PageDown => "PageDown",
        Key.Pause => "Pause",
        _ => null,
    };
}
