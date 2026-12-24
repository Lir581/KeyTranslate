using System.Globalization;

namespace KeyTranslate.Core;

public enum AppTheme
{
    System = 0,
    Light = 1,
    Dark = 2,
}

public enum UiLanguage
{
    English = 0,
    Russian = 1,
    Ukrainian = 2,
}

public sealed record UiStrings
{
    public required string Subtitle { get; init; }
    public required string FromLanguage { get; init; }
    public required string ToLanguage { get; init; }
    public required string ChooseLanguagePlaceholder { get; init; }
    public required string TranslationProviderLabel { get; init; }
    public required string TestButton { get; init; }
    public required string MyMemoryEmailLabel { get; init; }
    public required string MyMemoryEmailPlaceholder { get; init; }
    public required string AiCredentialsHeader { get; init; }
    public required string CredentialManagerBadge { get; init; }
    public required string EndpointUrlLabel { get; init; }
    public required string ApiKeyLabel { get; init; }
    public required string ApiKeyPlaceholder { get; init; }
    public required string ModelLabel { get; init; }
    public required string FreeKeysHint { get; init; }
    public required string TranslateAndReplaceLabel { get; init; }
    public required string ShowPopupLabel { get; init; }
    public required string AutoToggleHotkeyLabel { get; init; }
    public required string ClickToRecordPlaceholder { get; init; }
    public required string OptionalHotkeyPlaceholder { get; init; }
    public required string PressKeysPrompt { get; init; }
    public required string PressKeysClearPrompt { get; init; }
    public required string HoldModifierHint { get; init; }
    public required string UnsupportedKeyHint { get; init; }
    public required string HotkeysHint { get; init; }
    public required string AutoDelayLabel { get; init; }
    public required string AutoTranslateOn { get; init; }
    public required string AutoTranslateOff { get; init; }
    public required string RunAtStartup { get; init; }
    public required string SaveSettings { get; init; }
    public required string ThemeSystem { get; init; }
    public required string ThemeLight { get; init; }
    public required string ThemeDark { get; init; }

    public required string CopyTranslation { get; init; }
    public required string Copied { get; init; }
    public required string CloseEsc { get; init; }

    public required string TrayOpenSettings { get; init; }
    public required string TrayAutoTranslate { get; init; }
    public required string TrayAutoDelay { get; init; }
    public required string TrayExit { get; init; }
    public required Func<int, string> TraySecondsFormat { get; init; }

    public required string StatusChooseLanguages { get; init; }
    public required string StatusTranslating { get; init; }
    public required string StatusCanceled { get; init; }
    public required string StatusSkippedProtected { get; init; }
    public required Func<string, string> StatusReadyManual { get; init; }
    public required Func<int, string> StatusReadyAuto { get; init; }
    public required Func<int, string> StatusTypingDetected { get; init; }
    public required Func<int, string> StatusAutoTurnedOn { get; init; }
    public required Func<string, string> StatusAutoTurnedOff { get; init; }
    public required Func<int, string> StatusDelayUpdated { get; init; }
    public required Func<string, string, string> StatusTranslated { get; init; }
    public required Func<string, string, string> StatusShownInPopup { get; init; }
    public required Func<string, string> StatusTestingProvider { get; init; }
    public required Func<string, string> StatusProviderOk { get; init; }
    public required string StatusProviderTimedOut { get; init; }

    public static UiLanguage DetectFromCulture(CultureInfo? culture = null)
    {
        var iso = (culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
        return iso.ToLowerInvariant() switch
        {
            "uk" => UiLanguage.Ukrainian,
            "ru" => UiLanguage.Russian,
            _ => UiLanguage.English,
        };
    }

    public static UiStrings For(UiLanguage language) => language switch
    {
        UiLanguage.Russian => Russian,
        UiLanguage.Ukrainian => Ukrainian,
        _ => English,
    };

    public static UiStrings English { get; } = new()
    {
        Subtitle = "Translate text without leaving your app",
        FromLanguage = "From language",
        ToLanguage = "To language",
        ChooseLanguagePlaceholder = "Choose a language…",
        TranslationProviderLabel = "Translation provider",
        TestButton = "Test",
        MyMemoryEmailLabel = "Email for extended MyMemory limit (optional)",
        MyMemoryEmailPlaceholder = "you@example.com — raises limit from 5k to 50k chars/day",
        AiCredentialsHeader = "AI provider credentials",
        CredentialManagerBadge = "API key stored in Windows Credential Manager",
        EndpointUrlLabel = "API endpoint URL",
        ApiKeyLabel = "API key",
        ApiKeyPlaceholder = "Enter provider API key",
        ModelLabel = "Model",
        FreeKeysHint = "Free keys without a card: Groq (console.groq.com), Google AI Studio (aistudio.google.com), OpenRouter (:free models).",
        TranslateAndReplaceLabel = "Translate & replace",
        ShowPopupLabel = "Show popup",
        AutoToggleHotkeyLabel = "Auto-translate on/off",
        ClickToRecordPlaceholder = "Click to set",
        OptionalHotkeyPlaceholder = "None",
        PressKeysPrompt = "Press keys… (Esc)",
        PressKeysClearPrompt = "Press keys… (Bksp clears)",
        HoldModifierHint = "Hold Ctrl/Alt/Shift/Win + key",
        UnsupportedKeyHint = "Try F1–F24 or modifier + key",
        HotkeysHint = "Click any hotkey box and press a key combination. Read-only pages open the popup automatically.",
        AutoDelayLabel = "Auto delay (seconds)",
        AutoTranslateOn = "Auto-translate: ON",
        AutoTranslateOff = "Auto-translate: OFF",
        RunAtStartup = "Run KeyTranslate when Windows starts",
        SaveSettings = "Save settings",
        ThemeSystem = "System",
        ThemeLight = "Light",
        ThemeDark = "Dark",
        CopyTranslation = "Copy translation",
        Copied = "Copied ✓",
        CloseEsc = "Close (Esc)",
        TrayOpenSettings = "Open settings",
        TrayAutoTranslate = "Automatic translation",
        TrayAutoDelay = "Auto-translate delay",
        TrayExit = "Exit KeyTranslate",
        TraySecondsFormat = s => $"{s} seconds",
        StatusChooseLanguages = "Choose source and target languages, then save settings",
        StatusTranslating = "Translating selection… · press hotkey again to cancel",
        StatusCanceled = "Translation canceled.",
        StatusSkippedProtected = "Auto-translate skipped in protected window · ready",
        StatusReadyManual = hk => $"Ready · press {hk} after selecting text",
        StatusReadyAuto = s => $"Ready · auto-translate is on · {s} sec pause",
        StatusTypingDetected = s => $"Typing detected · translating after {s} sec pause",
        StatusAutoTurnedOn = s => $"Auto-translate on · waits {s} sec after typing",
        StatusAutoTurnedOff = hk => $"Auto-translate off · press {hk} after highlighting text",
        StatusDelayUpdated = s => $"Auto-translate delay set to {s} sec",
        StatusTranslated = (src, dst) => $"Translated {src} → {dst} · ready",
        StatusShownInPopup = (src, dst) => $"Translated {src} → {dst} · shown in popup",
        StatusTestingProvider = p => $"Testing {p}…",
        StatusProviderOk = sample => $"Provider OK · \"Hello, world!\" → \"{sample}\"",
        StatusProviderTimedOut = "Provider test timed out.",
    };

    public static UiStrings Russian { get; } = new()
    {
        Subtitle = "Перевод текста без переключения окон",
        FromLanguage = "Исходный язык",
        ToLanguage = "Язык перевода",
        ChooseLanguagePlaceholder = "Выберите язык…",
        TranslationProviderLabel = "Провайдер перевода",
        TestButton = "Тест",
        MyMemoryEmailLabel = "Email для увеличения лимита MyMemory (необязательно)",
        MyMemoryEmailPlaceholder = "you@example.com — поднимает лимит с 5 000 до 50 000 симв./день",
        AiCredentialsHeader = "Доступ к ИИ-провайдеру",
        CredentialManagerBadge = "Ключ хранится в Диспетчере учётных данных Windows",
        EndpointUrlLabel = "URL эндпоинта API",
        ApiKeyLabel = "API-ключ",
        ApiKeyPlaceholder = "Введите API-ключ провайдера",
        ModelLabel = "Модель",
        FreeKeysHint = "Бесплатные ключи без карты: Groq (console.groq.com), Google AI Studio (aistudio.google.com), OpenRouter (:free модели).",
        TranslateAndReplaceLabel = "Перевести и заменить",
        ShowPopupLabel = "Окно перевода",
        AutoToggleHotkeyLabel = "Авто-перевод вкл/выкл",
        ClickToRecordPlaceholder = "Нажмите…",
        OptionalHotkeyPlaceholder = "Откл.",
        PressKeysPrompt = "Нажмите клавиши… (Esc)",
        PressKeysClearPrompt = "Клавиши… (Bksp — очистить)",
        HoldModifierHint = "Зажмите Ctrl/Alt/Shift/Win + клавишу",
        UnsupportedKeyHint = "F1–F24 или модификатор + клавиша",
        HotkeysHint = "Кликните по полю хоткея и нажмите комбинацию. На страницах только для чтения окно перевода откроется автоматически.",
        AutoDelayLabel = "Задержка авто-перевода (сек)",
        AutoTranslateOn = "Авто-перевод: ВКЛ",
        AutoTranslateOff = "Авто-перевод: ВЫКЛ",
        RunAtStartup = "Запускать KeyTranslate вместе с Windows",
        SaveSettings = "Сохранить настройки",
        ThemeSystem = "Авто",
        ThemeLight = "Светлая",
        ThemeDark = "Тёмная",
        CopyTranslation = "Копировать перевод",
        Copied = "Скопировано ✓",
        CloseEsc = "Закрыть (Esc)",
        TrayOpenSettings = "Открыть настройки",
        TrayAutoTranslate = "Автоматический перевод",
        TrayAutoDelay = "Задержка авто-перевода",
        TrayExit = "Выйти из KeyTranslate",
        TraySecondsFormat = s => $"{s} сек.",
        StatusChooseLanguages = "Выберите языки перевода и нажмите «Сохранить настройки»",
        StatusTranslating = "Перевод выделенного текста… · нажмите хоткей ещё раз для отмены",
        StatusCanceled = "Перевод отменён.",
        StatusSkippedProtected = "Авто-перевод пропущен в защищённом окне · готов",
        StatusReadyManual = hk => $"Готов · выделите текст и нажмите {hk}",
        StatusReadyAuto = s => $"Готов · авто-перевод включён · пауза {s} сек",
        StatusTypingDetected = s => $"Набор текста · перевод после паузы {s} сек",
        StatusAutoTurnedOn = s => $"Авто-перевод включён · ждёт {s} сек после набора",
        StatusAutoTurnedOff = hk => $"Авто-перевод выключен · выделите текст и нажмите {hk}",
        StatusDelayUpdated = s => $"Задержка авто-перевода: {s} сек",
        StatusTranslated = (src, dst) => $"Переведено {src} → {dst} · готов",
        StatusShownInPopup = (src, dst) => $"Переведено {src} → {dst} · открыто в окне",
        StatusTestingProvider = p => $"Проверка {p}…",
        StatusProviderOk = sample => $"Провайдер работает · \"Hello, world!\" → \"{sample}\"",
        StatusProviderTimedOut = "Превышено время ожидания ответа провайдера.",
    };

    public static UiStrings Ukrainian { get; } = new()
    {
        Subtitle = "Переклад тексту без перемикання вікон",
        FromLanguage = "Мова оригіналу",
        ToLanguage = "Мова перекладу",
        ChooseLanguagePlaceholder = "Оберіть мову…",
        TranslationProviderLabel = "Провайдер перекладу",
        TestButton = "Тест",
        MyMemoryEmailLabel = "Email для збільшення ліміту MyMemory (необов'язково)",
        MyMemoryEmailPlaceholder = "you@example.com — підвищує ліміт з 5 000 до 50 000 симв./день",
        AiCredentialsHeader = "Доступ до ШІ-провайдера",
        CredentialManagerBadge = "Ключ зберігається у Менеджері облікових даних Windows",
        EndpointUrlLabel = "URL ендпоінта API",
        ApiKeyLabel = "API-ключ",
        ApiKeyPlaceholder = "Введіть API-ключ провайдера",
        ModelLabel = "Модель",
        FreeKeysHint = "Безкоштовні ключі без картки: Groq (console.groq.com), Google AI Studio (aistudio.google.com), OpenRouter (:free моделі).",
        TranslateAndReplaceLabel = "Перекласти і замінити",
        ShowPopupLabel = "Вікно перекладу",
        AutoToggleHotkeyLabel = "Авто-переклад увімк/вимк",
        ClickToRecordPlaceholder = "Натисніть…",
        OptionalHotkeyPlaceholder = "Вимк.",
        PressKeysPrompt = "Натисніть клавіші… (Esc)",
        PressKeysClearPrompt = "Клавіші… (Bksp — очистити)",
        HoldModifierHint = "Затисніть Ctrl/Alt/Shift/Win + клавішу",
        UnsupportedKeyHint = "F1–F24 або модифікатор + клавіша",
        HotkeysHint = "Клікніть по полю хоткея та натисніть комбінацію. На сторінках лише для читання вікно перекладу відкриється автоматично.",
        AutoDelayLabel = "Затримка авто-перекладу (сек)",
        AutoTranslateOn = "Авто-переклад: УВІМК",
        AutoTranslateOff = "Авто-переклад: ВИМК",
        RunAtStartup = "Запускати KeyTranslate разом із Windows",
        SaveSettings = "Зберегти налаштування",
        ThemeSystem = "Авто",
        ThemeLight = "Світла",
        ThemeDark = "Темна",
        CopyTranslation = "Копіювати переклад",
        Copied = "Скопійовано ✓",
        CloseEsc = "Закрити (Esc)",
        TrayOpenSettings = "Відкрити налаштування",
        TrayAutoTranslate = "Автоматичний переклад",
        TrayAutoDelay = "Затримка авто-перекладу",
        TrayExit = "Вийти з KeyTranslate",
        TraySecondsFormat = s => $"{s} сек.",
        StatusChooseLanguages = "Оберіть мови перекладу та натисніть «Зберегти налаштування»",
        StatusTranslating = "Переклад виділеного тексту… · натисніть хоткей ще раз для скасування",
        StatusCanceled = "Переклад скасовано.",
        StatusSkippedProtected = "Авто-переклад пропущено в захищеному вікні · готовий",
        StatusReadyManual = hk => $"Готовий · виділіть текст і натисніть {hk}",
        StatusReadyAuto = s => $"Готовий · авто-переклад увімкнено · пауза {s} сек",
        StatusTypingDetected = s => $"Набір тексту · переклад після паузи {s} сек",
        StatusAutoTurnedOn = s => $"Авто-переклад увімкнено · чекає {s} сек після набору",
        StatusAutoTurnedOff = hk => $"Авто-переклад вимкнено · виділіть текст і натисніть {hk}",
        StatusDelayUpdated = s => $"Затримка авто-перекладу: {s} сек",
        StatusTranslated = (src, dst) => $"Перекладено {src} → {dst} · готовий",
        StatusShownInPopup = (src, dst) => $"Перекладено {src} → {dst} · відкрито у вікні",
        StatusTestingProvider = p => $"Перевірка {p}…",
        StatusProviderOk = sample => $"Провайдер працює · \"Hello, world!\" → \"{sample}\"",
        StatusProviderTimedOut = "Перевищено час очікування відповіді провайдера.",
    };
}
