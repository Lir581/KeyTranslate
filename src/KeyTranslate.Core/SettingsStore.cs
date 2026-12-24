using System.Text.Json;

namespace KeyTranslate.Core;

public sealed class SettingsStore
{
    private const string FileName = "settings.json";
    private const string LegacyFileName = "keytranslate.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string directory;
    private readonly string? legacyDirectory;
    private readonly bool detectCultureOnFirstRun;

    public SettingsStore(string? directory = null, string? legacyDirectory = null)
    {
        detectCultureOnFirstRun = directory is null;
        this.directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyTranslate");
        this.legacyDirectory = legacyDirectory ?? AppContext.BaseDirectory;
    }

    public string FilePath => Path.Combine(directory, FileName);

    public Settings Load()
    {
        foreach (var path in Candidates())
        {
            try
            {
                if (!File.Exists(path)) continue;
                var loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path));
                if (loaded is not null) return loaded.Normalize();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }
        var defaults = new Settings().Normalize();
        return detectCultureOnFirstRun
            ? defaults with { UiLanguage = UiStrings.DetectFromCulture() }
            : defaults;
    }

    public void Save(Settings settings)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new UserFacingException($"Could not save settings to {FilePath}: {e.Message}", e);
        }
    }

    private IEnumerable<string> Candidates()
    {
        yield return FilePath;
        if (legacyDirectory is not null) yield return Path.Combine(legacyDirectory, LegacyFileName);
    }
}
