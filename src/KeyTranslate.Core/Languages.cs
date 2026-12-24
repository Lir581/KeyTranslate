namespace KeyTranslate.Core;

public static class Languages
{
    public const string AutoDetect = "Auto-detect";

    private static readonly (string Name, string Code)[] All =
    [
        (AutoDetect, "autodetect"),
        ("English", "en"),
        ("Russian", "ru"),
        ("Ukrainian", "uk"),
        ("German", "de"),
        ("French", "fr"),
        ("Spanish", "es"),
        ("Polish", "pl"),
        ("Italian", "it"),
        ("Portuguese", "pt"),
        ("Japanese", "ja"),
        ("Chinese", "zh"),
    ];

    public static IReadOnlyList<string> SourceNames { get; } = All.Select(l => l.Name).ToArray();
    public static IReadOnlyList<string> TargetNames { get; } = All.Where(l => l.Name != AutoDetect).Select(l => l.Name).ToArray();

    public static bool IsKnownSource(string? name) => name is not null && SourceNames.Contains(name, StringComparer.OrdinalIgnoreCase);
    public static bool IsKnownTarget(string? name) => name is not null && TargetNames.Contains(name, StringComparer.OrdinalIgnoreCase);

    public static string Code(string name) =>
        All.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)).Code
        ?? throw new UserFacingException($"Unknown language: {name}");
}
