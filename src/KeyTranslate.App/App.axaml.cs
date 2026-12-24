using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using KeyTranslate.App.ViewModels;
using KeyTranslate.App.Views;
using KeyTranslate.App.Views.Controls;
using KeyTranslate.Core;
using KeyTranslate.Core.Platform;
using KeyTranslate.Platform.Windows;

namespace KeyTranslate.App;

public partial class App : Application
{
    private static readonly int[] DelayChoices = [1, 2, 3, 5, 10, 15, 20, 30];

    private IClassicDesktopStyleApplicationLifetime? desktop;
    private AppHost? host;
    private MainWindow? window;
    private ResultWindow? resultWindow;
    private TrayIcon? tray;
    private NativeMenuItem? openItem;
    private NativeMenuItem? autoItem;
    private NativeMenuItem? delayParentItem;
    private NativeMenuItem? exitItem;
    private readonly List<(int Seconds, NativeMenuItem Item)> delayItems = [];

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            desktop = lifetime;
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            host = new AppHost(CreatePlatformServices(), new SettingsStore());
            ApplyTheme(host.Settings.Theme);

            HotkeyBox.RecordingActiveChanged += active =>
            {
                if (host is not null) host.IsRecordingHotkey = active;
            };

            window = new MainWindow { DataContext = new MainViewModel(host) };
            CreateTrayIcon();

            host.SettingsChanged += (_, _) =>
            {
                ApplyTheme(host.Settings.Theme);
                UpdateTrayMenu();
            };
            host.StatusChanged += (_, status) => UpdateTrayToolTip(status);
            host.PopupRequested += (_, popup) => ShowResultPopup(popup);
            host.Start();

            if (SingleInstance.Current is { } instance)
                instance.ActivationRequested += () => Dispatcher.UIThread.Post(() => window.ShowFromTray());

            var startInTray = desktop.Args?.Contains("--tray") == true;
            if (!startInTray || !host.Settings.LanguagesConfigured) window.Show();

            desktop.Exit += (_, _) => Cleanup();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ApplyTheme(AppTheme theme)
    {
        RequestedThemeVariant = theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    private static IPlatformServices CreatePlatformServices() =>
        OperatingSystem.IsWindows() ? new WindowsPlatformServices() : new UnsupportedPlatformServices();

    private void ShowResultPopup(TranslationPopup popup)
    {
        resultWindow ??= new ResultWindow();
        resultWindow.Present(popup, host?.Settings.UiLanguage ?? UiLanguage.English);
    }

    private void CreateTrayIcon()
    {
        var menu = new NativeMenu();

        openItem = new NativeMenuItem("Open settings");
        openItem.Click += (_, _) => window?.ShowFromTray();
        menu.Add(openItem);

        autoItem = new NativeMenuItem("Automatic translation") { ToggleType = MenuItemToggleType.CheckBox };
        autoItem.Click += (_, _) => host?.ToggleAutoTranslate();
        menu.Add(autoItem);

        var delayMenu = new NativeMenu();
        foreach (var seconds in DelayChoices)
        {
            var item = new NativeMenuItem($"{seconds} seconds") { ToggleType = MenuItemToggleType.Radio };
            item.Click += (_, _) => host?.SetDelay(seconds);
            delayMenu.Add(item);
            delayItems.Add((seconds, item));
        }
        delayParentItem = new NativeMenuItem("Auto-translate delay") { Menu = delayMenu };
        menu.Add(delayParentItem);

        menu.Add(new NativeMenuItemSeparator());
        exitItem = new NativeMenuItem("Exit KeyTranslate");
        exitItem.Click += (_, _) => ExitApplication();
        menu.Add(exitItem);

        tray = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://KeyTranslate/Assets/KeyTranslate.ico"))),
            ToolTipText = "KeyTranslate",
            Menu = menu,
            IsVisible = true,
        };
        tray.Clicked += (_, _) => window?.ShowFromTray();
        TrayIcon.SetIcons(this, [tray]);
        UpdateTrayMenu();
    }

    private void UpdateTrayMenu()
    {
        if (host is null || autoItem is null) return;
        var strings = host.Strings;
        if (openItem is not null) openItem.Header = strings.TrayOpenSettings;
        autoItem.Header = strings.TrayAutoTranslate;
        autoItem.IsChecked = host.Settings.AutoTranslate;
        if (delayParentItem is not null) delayParentItem.Header = strings.TrayAutoDelay;
        if (exitItem is not null) exitItem.Header = strings.TrayExit;
        foreach (var (seconds, item) in delayItems)
        {
            item.Header = strings.TraySecondsFormat(seconds);
            item.IsChecked = seconds == host.Settings.DelaySeconds;
        }
    }

    private void UpdateTrayToolTip(Status status)
    {
        if (tray is null) return;
        var text = $"KeyTranslate · {status.Text}";
        tray.ToolTipText = text.Length <= 127 ? text : text[..126] + "…";
    }

    private void ExitApplication()
    {
        if (resultWindow is not null)
        {
            resultWindow.AllowClose = true;
            resultWindow.Close();
        }
        if (window is not null)
        {
            window.AllowClose = true;
            window.Close();
        }
        desktop?.Shutdown();
    }

    private void Cleanup()
    {
        if (tray is not null) tray.IsVisible = false;
        tray?.Dispose();
        host?.Dispose();
        host = null;
    }
}
