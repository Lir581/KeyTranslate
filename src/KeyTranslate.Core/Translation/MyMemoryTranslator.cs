using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KeyTranslate.Core.Translation;

public sealed class MyMemoryTranslator : ITranslator, IDisposable
{
    internal const int MaxChunkLength = 450;
    public const int MaxTextLength = 10_000;

    private readonly HttpClient http;
    private readonly bool ownsClient;
    private readonly Func<string?>? emailProvider;

    public MyMemoryTranslator(HttpClient? http = null, Func<string?>? emailProvider = null)
    {
        ownsClient = http is null;
        this.http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        this.emailProvider = emailProvider;
    }

    public async Task<string> TranslateAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new UserFacingException("Nothing to translate.");
        if (text.Length > MaxTextLength) throw new UserFacingException($"Text is too long ({text.Length} chars). The limit is {MaxTextLength}.");

        var langPair = $"{Languages.Code(sourceLanguage)}|{Languages.Code(targetLanguage)}";
        var chunks = TextChunker.Split(text, MaxChunkLength);
        var translated = new List<string>(chunks.Count);
        foreach (var chunk in chunks)
            translated.Add(chunk.Body.Length == 0 ? "" : await TranslateChunkAsync(chunk.Body, langPair, cancellationToken));
        return TextChunker.Join(chunks, translated);
    }

    private async Task<string> TranslateChunkAsync(string text, string langPair, CancellationToken cancellationToken)
    {
        var email = emailProvider?.Invoke()?.Trim();
        var deParam = !string.IsNullOrWhiteSpace(email) ? $"&de={Uri.EscapeDataString(email)}" : "";
        var url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair={Uri.EscapeDataString(langPair)}{deParam}";
        string json;
        HttpStatusCode status;
        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            status = response.StatusCode;
            json = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (TaskCanceledException e) when (!cancellationToken.IsCancellationRequested)
        {
            throw new UserFacingException("The translation service did not respond in time.", e);
        }
        catch (HttpRequestException e)
        {
            throw new UserFacingException("Could not reach the translation service. Check your internet connection.", e);
        }

        MyMemoryResponse? result = null;
        try { result = JsonSerializer.Deserialize<MyMemoryResponse>(json); }
        catch (JsonException) { }

        var apiStatus = result?.ResponseStatus.ValueKind switch
        {
            JsonValueKind.Number => result.ResponseStatus.GetInt32().ToString(),
            JsonValueKind.String => result.ResponseStatus.GetString(),
            _ => null,
        };
        var details = result?.ResponseDetails ?? "";

        if (status is HttpStatusCode.TooManyRequests || IsDailyQuota(details))
            throw new UserFacingException("MyMemory daily limit reached. Try again after the service resets its quota.");
        if (details.Contains("DISTINCT LANGUAGES", StringComparison.OrdinalIgnoreCase))
            throw new UserFacingException("The selected text already appears to be in the target language (or pick a specific source language instead of Auto-detect).");
        if (details.Contains("LENGTH", StringComparison.OrdinalIgnoreCase))
            throw new UserFacingException("MyMemory rejected the text as too long.");
        if ((int)status >= 400)
            throw new UserFacingException($"Translation service error (HTTP {(int)status}). {details}".Trim());
        if (apiStatus is not null && apiStatus != "200")
            throw new UserFacingException($"MyMemory returned an error: {details}".Trim());
        if (result?.ResponseData?.TranslatedText is not { Length: > 0 } value)
            throw new UserFacingException("The free translation service returned no translation.");

        return WebUtility.HtmlDecode(value);
    }

    private static bool IsDailyQuota(string details) =>
        details.Contains("QUOTA", StringComparison.OrdinalIgnoreCase)
        || details.Contains("ALL AVAILABLE FREE TRANSLATIONS", StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        if (ownsClient) http.Dispose();
    }

    private sealed class MyMemoryResponse
    {
        [JsonPropertyName("responseStatus")] public JsonElement ResponseStatus { get; set; }
        [JsonPropertyName("responseDetails")] public string? ResponseDetails { get; set; }
        [JsonPropertyName("responseData")] public ResponseDataModel? ResponseData { get; set; }
    }

    private sealed class ResponseDataModel
    {
        [JsonPropertyName("translatedText")] public string? TranslatedText { get; set; }
    }
}
