using KeyTranslate.Core;
using KeyTranslate.Core.Platform;
using KeyTranslate.Core.Translation;

namespace KeyTranslate.App;

public sealed class AppHost : IDisposable
{
    private readonly SettingsStore store;
    private readonly IPlatformServices platform;
    private readonly MyMemoryTranslator myMemory;
    private readonly OpenAiCompatibleTranslator openAi;
    private readonly TranslationController controller;

    public AppHost(IPlatformServices platform, SettingsStore store)
    {
        this.platform = platform;
        this.store = store;
        Settings = store.Load();

        myMemory = new MyMemoryTranslator(emailProvider: () => Settings.MyMemoryEmail);
        openAi = new OpenAiCompatibleTranslator(() => new OpenAiOptions(
            Settings.Provider,
            ReadApiKey(Settings.Provider),
            Settings.AiModel,
            Settings.CustomEndpoint));

        var router = new ProviderRouter(() => Settings.Provider, myMemory, openAi);

        controller = new TranslationController(router, platform.Selection, () => Settings);
        controller.StatusChanged += (_, status) => SetStatus(status);
        controller.PopupRequested += (_, popup) => PopupRequested?.Invoke(this, popup);
        platform.Hotkeys.Pressed += OnHotkey;
        platform.Typing.TypingDetected += (_, _) =>
        {
            if (!IsRecordingHotkey) controller.NotifyTyping();
        };
        platform.Typing.TypingCanceled += (_, _) => controller.CancelPendingAutoTranslate(restoreReadyStatus: true);
    }

    public Settings Settings { get; private set; }
    public UiStrings Strings => UiStrings.For(Settings.UiLanguage);
    public Status Status { get; private set; } = new("Starting…", StatusKind.Working);
    public bool StartupSupported => platform.Startup.IsSupported;

    public bool IsRecordingHotkey { get; set; }

    public event EventHandler? SettingsChanged;
    public event EventHandler<Status>? StatusChanged;
    public event EventHandler<TranslationPopup>? PopupRequested;

    public string ReadApiKey(TranslationProvider provider) =>
        provider == TranslationProvider.MyMemory ? "" : platform.Secrets.Read($"ApiKey.{provider}");

    public void Start()
    {
        ApplyTypingMonitor();
        if (RegisterHotkeys()) ReportReady();
    }

    public void Save(Settings updated, string? apiKey = null)
    {
        updated = updated.Normalize();
        updated.Validate();

        var preset = ProviderCatalog.Get(updated.Provider);
        if (preset.RequiresKey && string.IsNullOrWhiteSpace(apiKey))
            throw new UserFacingException($"Enter your {preset.DisplayName} API key.");

        if (platform.Startup.IsSupported) platform.Startup.Apply(updated.RunAtStartup);
        if (updated.Provider != TranslationProvider.MyMemory && apiKey is not null)
            platform.Secrets.Write($"ApiKey.{updated.Provider}", apiKey);

        store.Save(updated);
        Settings = updated;
        ApplyTypingMonitor();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
        if (RegisterHotkeys()) ReportReady();
    }

    public async Task<string> TestProviderAsync(Settings draft, string? draftApiKey, CancellationToken cancellationToken)
    {
        draft = draft.Normalize();
        var source = Languages.IsKnownSource(draft.Source) && draft.Source != Languages.AutoDetect ? draft.Source : "English";
        var target = Languages.IsKnownTarget(draft.Target) && !string.Equals(draft.Target, source, StringComparison.OrdinalIgnoreCase)
            ? draft.Target
            : (source == "English" ? "Ukrainian" : "English");

        if (draft.Provider == TranslationProvider.MyMemory)
        {
            if (!string.IsNullOrWhiteSpace(draft.MyMemoryEmail) && !draft.MyMemoryEmail.Contains('@'))
                throw new UserFacingException("Enter a valid email address for MyMemory (or leave it empty).");
            using var probe = new MyMemoryTranslator(emailProvider: () => draft.MyMemoryEmail);
            return await probe.TranslateAsync("Hello, world!", "English", target, cancellationToken);
        }

        var preset = ProviderCatalog.Get(draft.Provider);
        if (preset.RequiresKey && string.IsNullOrWhiteSpace(draftApiKey))
            throw new UserFacingException($"Enter your {preset.DisplayName} API key first.");
        if (draft.Provider == TranslationProvider.CustomOpenAi
            && (!Uri.TryCreate(draft.CustomEndpoint, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
        {
            throw new UserFacingException("Enter a valid http(s) URL for the custom AI endpoint.");
        }

        using var aiProbe = new OpenAiCompatibleTranslator(() => new OpenAiOptions(
            draft.Provider,
            draftApiKey ?? "",
            draft.AiModel,
            draft.CustomEndpoint));
        return await aiProbe.TranslateAsync("Hello, world!", "English", target, cancellationToken);
    }

    public void ToggleAutoTranslate()
    {
        Update(Settings with { AutoTranslate = !Settings.AutoTranslate });
        if (!Settings.AutoTranslate) controller.CancelPendingAutoTranslate();
        SetStatus(Settings.AutoTranslate
            ? new Status(Strings.StatusAutoTurnedOn(Settings.DelaySeconds), StatusKind.Ok)
            : new Status(Strings.StatusAutoTurnedOff(Settings.Hotkey), StatusKind.Ok));
    }

    public void SetDelay(int seconds)
    {
        seconds = Math.Clamp(seconds, Settings.MinDelaySeconds, Settings.MaxDelaySeconds);
        if (seconds == Settings.DelaySeconds) return;
        Update(Settings with { DelaySeconds = seconds });
        SetStatus(new Status(Strings.StatusDelayUpdated(seconds), StatusKind.Ok));
    }

    public void SetTheme(AppTheme theme)
    {
        if (!Enum.IsDefined(theme) || theme == Settings.Theme) return;
        Update(Settings with { Theme = theme });
    }

    public void SetUiLanguage(UiLanguage language)
    {
        if (!Enum.IsDefined(language) || language == Settings.UiLanguage) return;
        Update(Settings with { UiLanguage = language });
        if (!controller.IsBusy) ReportReady();
    }

    private void Update(Settings updated)
    {
        Settings = updated;
        ApplyTypingMonitor();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
        try { store.Save(updated); }
        catch (UserFacingException e) { SetStatus(new Status(e.Message, StatusKind.Error)); }
    }

    private void OnHotkey(object? sender, HotkeyAction action)
    {
        if (IsRecordingHotkey) return;

        switch (action)
        {
            case HotkeyAction.Translate:
                _ = controller.TriggerManualAsync(replaceInPlace: true);
                break;
            case HotkeyAction.ShowTranslation:
                _ = controller.TriggerManualAsync(replaceInPlace: false);
                break;
            case HotkeyAction.ToggleAutoTranslate:
                ToggleAutoTranslate();
                break;
        }
    }

    private bool RegisterHotkeys()
    {
        var hotkeys = new Dictionary<HotkeyAction, Hotkey>();
        var errors = new List<string>();
        void Add(HotkeyAction action, string text, bool optional = false)
        {
            if (optional && string.IsNullOrWhiteSpace(text)) return;
            if (Hotkey.TryParse(text, out var hotkey, out var error)) hotkeys[action] = hotkey;
            else errors.Add(error!);
        }
        Add(HotkeyAction.Translate, Settings.Hotkey);
        Add(HotkeyAction.ShowTranslation, Settings.PopupHotkey, optional: true);
        Add(HotkeyAction.ToggleAutoTranslate, Settings.AutoToggleHotkey);
        errors.AddRange(platform.Hotkeys.Register(hotkeys));

        if (errors.Count == 0) return true;
        SetStatus(new Status(string.Join(" ", errors), StatusKind.Error));
        return false;
    }

    private void ApplyTypingMonitor()
    {
        try { platform.Typing.IsEnabled = Settings.AutoTranslate; }
        catch (UserFacingException e) { SetStatus(new Status(e.Message, StatusKind.Error)); }
    }

    private void ReportReady() => SetStatus(!Settings.LanguagesConfigured
        ? new Status(Strings.StatusChooseLanguages, StatusKind.Error)
        : Settings.AutoTranslate
            ? new Status(Strings.StatusReadyAuto(Settings.DelaySeconds), StatusKind.Ok)
            : new Status(Strings.StatusReadyManual(Settings.Hotkey), StatusKind.Ok));

    private void SetStatus(Status status)
    {
        Status = status;
        StatusChanged?.Invoke(this, status);
    }

    public void Dispose()
    {
        controller.CancelCurrentOperation();
        platform.Dispose();
        myMemory.Dispose();
        openAi.Dispose();
    }

    private sealed class ProviderRouter(Func<TranslationProvider> current, ITranslator myMemory, ITranslator openAi) : ITranslator
    {
        public Task<string> TranslateAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken) =>
            (current() == TranslationProvider.MyMemory ? myMemory : openAi)
                .TranslateAsync(text, sourceLanguage, targetLanguage, cancellationToken);
    }
}
