namespace KeyTranslate.Core.Translation;

public enum TranslationProvider
{
    MyMemory,
    Groq,
    Gemini,
    OpenRouter,
    CustomOpenAi,
}

public sealed record ProviderPreset(
    TranslationProvider Provider,
    string DisplayName,
    string Endpoint,
    string DefaultModel,
    bool RequiresKey,
    bool CustomEndpoint = false);

public static class ProviderCatalog
{
    public static IReadOnlyList<ProviderPreset> All { get; } =
    [
        new(TranslationProvider.MyMemory, "MyMemory (Free, no key)", "", "", RequiresKey: false),
        new(TranslationProvider.Groq, "Groq (Free AI key)", "https://api.groq.com/openai/v1/chat/completions", "llama-3.3-70b-versatile", RequiresKey: true),
        new(TranslationProvider.Gemini, "Google Gemini (Free AI key)", "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions", "gemini-2.5-flash", RequiresKey: true),
        new(TranslationProvider.OpenRouter, "OpenRouter (Free AI key)", "https://openrouter.ai/api/v1/chat/completions", "meta-llama/llama-3.3-70b-instruct:free", RequiresKey: true),
        new(TranslationProvider.CustomOpenAi, "Custom / Ollama (OpenAI-compatible)", "http://localhost:11434/v1/chat/completions", "llama3.2", RequiresKey: false, CustomEndpoint: true),
    ];

    public static ProviderPreset Get(TranslationProvider provider) =>
        All.FirstOrDefault(p => p.Provider == provider) ?? All[0];
}
