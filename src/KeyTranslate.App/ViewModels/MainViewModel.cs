using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyTranslate.Core;
using KeyTranslate.Core.Translation;

namespace KeyTranslate.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppHost host;
    private bool syncing;

    public MainViewModel(AppHost host)
    {
        this.host = host;
        LoadFromSettings(host.Settings);
        ApplyStatus(host.Status);
        host.SettingsChanged += (_, _) => SyncLiveSettings();
        host.StatusChanged += (_, status) => ApplyStatus(status);
    }

    public IReadOnlyList<string> SourceLanguages => Languages.SourceNames;
    public IReadOnlyList<string> TargetLanguages => Languages.TargetNames;
    public IReadOnlyList<ProviderPreset> Providers => ProviderCatalog.All;
    public bool StartupSupported => host.StartupSupported;

    [ObservableProperty] public partial string? Source { get; set; }
    [ObservableProperty] public partial string? Target { get; set; }
    [ObservableProperty] public partial string Hotkey { get; set; } = "";
    [ObservableProperty] public partial string PopupHotkey { get; set; } = "";
    [ObservableProperty] public partial string AutoToggleHotkey { get; set; } = "";
    [ObservableProperty] public partial bool RunAtStartup { get; set; }
    [ObservableProperty] public partial decimal? DelaySeconds { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeBadge))]
    public partial AppTheme Theme { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Strings))]
    [NotifyPropertyChangedFor(nameof(LanguageBadge))]
    [NotifyPropertyChangedFor(nameof(ThemeBadge))]
    [NotifyPropertyChangedFor(nameof(AutoButtonText))]
    public partial UiLanguage UiLanguage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMyMemory))]
    [NotifyPropertyChangedFor(nameof(IsAiProvider))]
    [NotifyPropertyChangedFor(nameof(IsCustomEndpoint))]
    [NotifyPropertyChangedFor(nameof(ModelPlaceholder))]
    public partial ProviderPreset SelectedProvider { get; set; } = ProviderCatalog.All[0];

    [ObservableProperty] public partial string MyMemoryEmail { get; set; } = "";
    [ObservableProperty] public partial string ApiKey { get; set; } = "";
    [ObservableProperty] public partial string AiModel { get; set; } = "";
    [ObservableProperty] public partial string CustomEndpoint { get; set; } = "";
    [ObservableProperty] public partial bool IsTestingProvider { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutoButtonText))]
    public partial bool AutoTranslate { get; set; }

    [ObservableProperty] public partial string StatusText { get; set; } = "";
    [ObservableProperty] public partial bool IsStatusWorking { get; set; }
    [ObservableProperty] public partial bool IsStatusError { get; set; }

    public UiStrings Strings => UiStrings.For(UiLanguage);
    public bool IsMyMemory => SelectedProvider.Provider == TranslationProvider.MyMemory;
    public bool IsAiProvider => SelectedProvider.Provider != TranslationProvider.MyMemory;
    public bool IsCustomEndpoint => SelectedProvider.CustomEndpoint;
    public string ModelPlaceholder => SelectedProvider.DefaultModel;
    public string AutoButtonText => AutoTranslate ? Strings.AutoTranslateOn : Strings.AutoTranslateOff;

    public string LanguageBadge => UiLanguage switch
    {
        UiLanguage.Russian => "RU",
        UiLanguage.Ukrainian => "UK",
        _ => "EN",
    };

    public string ThemeBadge => Theme switch
    {
        AppTheme.Light => $"☀ {Strings.ThemeLight}",
        AppTheme.Dark => $"☾ {Strings.ThemeDark}",
        _ => $"◐ {Strings.ThemeSystem}",
    };

    partial void OnSelectedProviderChanged(ProviderPreset value)
    {
        if (syncing) return;
        ApiKey = host.ReadApiKey(value.Provider);
        if (string.IsNullOrWhiteSpace(AiModel) || ProviderCatalog.All.Any(p => p.DefaultModel == AiModel))
            AiModel = value.DefaultModel;
        if (value.CustomEndpoint && string.IsNullOrWhiteSpace(CustomEndpoint))
            CustomEndpoint = value.Endpoint;
    }

    [RelayCommand]
    private void CycleTheme()
    {
        var next = Theme switch
        {
            AppTheme.System => AppTheme.Light,
            AppTheme.Light => AppTheme.Dark,
            _ => AppTheme.System,
        };
        host.SetTheme(next);
    }

    [RelayCommand]
    private void CycleLanguage()
    {
        var next = UiLanguage switch
        {
            UiLanguage.English => UiLanguage.Russian,
            UiLanguage.Russian => UiLanguage.Ukrainian,
            _ => UiLanguage.English,
        };
        host.SetUiLanguage(next);
    }

    [RelayCommand]
    private void Save()
    {
        try
        {
            host.Save(BuildDraftSettings(), ApiKey);
            LoadFromSettings(host.Settings);
        }
        catch (UserFacingException e)
        {
            ApplyStatus(new Status(e.Message, StatusKind.Error));
        }
    }

    [RelayCommand]
    private async Task TestProviderAsync()
    {
        if (IsTestingProvider) return;
        IsTestingProvider = true;
        ApplyStatus(new Status(Strings.StatusTestingProvider(SelectedProvider.DisplayName), StatusKind.Working));
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var sample = await host.TestProviderAsync(BuildDraftSettings(), ApiKey, cts.Token);
            ApplyStatus(new Status(Strings.StatusProviderOk(sample), StatusKind.Ok));
        }
        catch (UserFacingException e)
        {
            ApplyStatus(new Status(e.Message, StatusKind.Error));
        }
        catch (OperationCanceledException)
        {
            ApplyStatus(new Status(Strings.StatusProviderTimedOut, StatusKind.Error));
        }
        finally
        {
            IsTestingProvider = false;
        }
    }

    [RelayCommand]
    private void ToggleAuto() => host.ToggleAutoTranslate();

    partial void OnDelaySecondsChanged(decimal? value)
    {
        if (!syncing && value is { } seconds) host.SetDelay((int)seconds);
    }

    private Settings BuildDraftSettings() => host.Settings with
    {
        Source = Source ?? "",
        Target = Target ?? "",
        Hotkey = Hotkey,
        PopupHotkey = PopupHotkey,
        AutoToggleHotkey = AutoToggleHotkey,
        RunAtStartup = RunAtStartup,
        Provider = SelectedProvider.Provider,
        MyMemoryEmail = MyMemoryEmail,
        AiModel = AiModel,
        CustomEndpoint = CustomEndpoint,
        Theme = Theme,
        UiLanguage = UiLanguage,
    };

    private void LoadFromSettings(Settings settings)
    {
        syncing = true;
        try
        {
            Source = string.IsNullOrEmpty(settings.Source) ? null : settings.Source;
            Target = string.IsNullOrEmpty(settings.Target) ? null : settings.Target;
            Hotkey = settings.Hotkey;
            PopupHotkey = settings.PopupHotkey;
            AutoToggleHotkey = settings.AutoToggleHotkey;
            RunAtStartup = settings.RunAtStartup;
            DelaySeconds = settings.DelaySeconds;
            AutoTranslate = settings.AutoTranslate;
            Theme = settings.Theme;
            UiLanguage = settings.UiLanguage;

            SelectedProvider = ProviderCatalog.Get(settings.Provider);
            MyMemoryEmail = settings.MyMemoryEmail;
            AiModel = string.IsNullOrWhiteSpace(settings.AiModel) ? SelectedProvider.DefaultModel : settings.AiModel;
            CustomEndpoint = string.IsNullOrWhiteSpace(settings.CustomEndpoint) ? SelectedProvider.Endpoint : settings.CustomEndpoint;
            ApiKey = host.ReadApiKey(settings.Provider);
        }
        finally { syncing = false; }
    }

    private void SyncLiveSettings()
    {
        syncing = true;
        try
        {
            AutoTranslate = host.Settings.AutoTranslate;
            DelaySeconds = host.Settings.DelaySeconds;
            Theme = host.Settings.Theme;
            UiLanguage = host.Settings.UiLanguage;
        }
        finally { syncing = false; }
    }

    private void ApplyStatus(Status status)
    {
        StatusText = status.Text;
        IsStatusWorking = status.Kind == StatusKind.Working;
        IsStatusError = status.Kind == StatusKind.Error;
    }
}
