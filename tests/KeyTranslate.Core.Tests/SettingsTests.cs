using KeyTranslate.Core;

namespace KeyTranslate.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "kt-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void Save_and_load_round_trip()
    {
        var store = new SettingsStore(Path.Combine(root, "app"), Path.Combine(root, "legacy"));
        var settings = new Settings { Source = "English", Target = "Ukrainian", Hotkey = "Ctrl+Alt+T", DelaySeconds = 5, AutoTranslate = true };

        store.Save(settings);

        Assert.Equal(settings, store.Load());
    }

    [Fact]
    public void Migrates_legacy_file_next_to_executable()
    {
        var legacy = Path.Combine(root, "legacy");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "keytranslate.json"),
            """{ "Source": "Russian", "Target": "English", "Hotkey": "Ctrl+Alt+A", "AutoTranslate": false, "RunAtStartup": false, "DelaySeconds": 99 }""");

        var loaded = new SettingsStore(Path.Combine(root, "app"), legacy).Load();

        Assert.Equal("Russian", loaded.Source);
        Assert.Equal("F8", loaded.Hotkey);
        Assert.Equal("F7", loaded.AutoToggleHotkey);
        Assert.Equal(Settings.MaxDelaySeconds, loaded.DelaySeconds);
    }

    [Fact]
    public void Corrupt_file_falls_back_to_defaults()
    {
        var dir = Path.Combine(root, "app");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "settings.json"), "{ not json");

        var loaded = new SettingsStore(dir, Path.Combine(root, "none")).Load();

        Assert.Equal(new Settings().Normalize(), loaded);
    }

    [Theory]
    [InlineData("", "English", "F8", "F7")]
    [InlineData("English", "English", "F8", "F7")]
    [InlineData("English", "Auto-detect", "F8", "F7")]
    [InlineData("English", "German", "F8", "F8")]
    [InlineData("English", "German", "Q", "F7")]
    public void Validate_rejects_bad_settings(string source, string target, string hotkey, string toggle)
    {
        var settings = new Settings { Source = source, Target = target, Hotkey = hotkey, AutoToggleHotkey = toggle };
        Assert.Throws<UserFacingException>(settings.Validate);
    }

    [Fact]
    public void PopupHotkey_can_be_empty_but_rejects_duplicates_and_normalize_clears_clashes()
    {
        var withoutPopup = new Settings { Source = "English", Target = "German", PopupHotkey = "" };
        withoutPopup.Validate();

        var clashingPopup = new Settings { Source = "English", Target = "German", Hotkey = "F8", PopupHotkey = "F8" };
        Assert.Throws<UserFacingException>(clashingPopup.Validate);

        var migrated = new Settings { Source = "English", Target = "German", Hotkey = "Shift+F8" }.Normalize();
        Assert.Equal("", migrated.PopupHotkey);
        migrated.Validate();
    }

    [Fact]
    public void Theme_and_UiLanguage_persist_and_detect_culture_correctly()
    {
        Assert.Equal(UiLanguage.Ukrainian, UiStrings.DetectFromCulture(new System.Globalization.CultureInfo("uk-UA")));
        Assert.Equal(UiLanguage.Russian, UiStrings.DetectFromCulture(new System.Globalization.CultureInfo("ru-RU")));
        Assert.Equal(UiLanguage.English, UiStrings.DetectFromCulture(new System.Globalization.CultureInfo("en-US")));
        Assert.Equal(UiLanguage.English, UiStrings.DetectFromCulture(new System.Globalization.CultureInfo("de-DE")));

        foreach (var lang in new[] { UiLanguage.English, UiLanguage.Russian, UiLanguage.Ukrainian })
        {
            var s = UiStrings.For(lang);
            Assert.False(string.IsNullOrWhiteSpace(s.SaveSettings));
            Assert.Contains("F8", s.StatusReadyManual("F8"));
            Assert.Contains("5", s.StatusReadyAuto(5));
        }

        var store = new SettingsStore(Path.Combine(root, "themed"), Path.Combine(root, "none"));
        var saved = new Settings
        {
            Source = "English",
            Target = "Ukrainian",
            Theme = AppTheme.Dark,
            UiLanguage = UiLanguage.Ukrainian,
        };
        store.Save(saved);
        var loaded = store.Load();
        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal(UiLanguage.Ukrainian, loaded.UiLanguage);

        var outOfRange = (saved with { Theme = (AppTheme)99, UiLanguage = (UiLanguage)99 }).Normalize();
        Assert.Equal(AppTheme.System, outOfRange.Theme);
        Assert.Equal(UiLanguage.English, outOfRange.UiLanguage);
    }
}
