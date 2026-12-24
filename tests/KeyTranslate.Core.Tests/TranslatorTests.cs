using System.Net;
using System.Text;
using KeyTranslate.Core;
using KeyTranslate.Core.Translation;

namespace KeyTranslate.Core.Tests;

public class TranslatorTests
{
    [Fact]
    public async Task MyMemory_includes_de_email_when_configured()
    {
        Uri? capturedUri = null;
        using var client = new HttpClient(new StubHandler(req =>
        {
            capturedUri = req.RequestUri;
            return JsonResponse("""{"responseStatus":200,"responseData":{"translatedText":"Привет"}}""");
        }));

        using var translator = new MyMemoryTranslator(client, () => "user@example.com");
        var result = await translator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None);

        Assert.Equal("Привет", result);
        Assert.NotNull(capturedUri);
        Assert.Contains("de=user%40example.com", capturedUri!.Query);
    }

    [Fact]
    public async Task OpenAiCompatible_sends_bearer_key_and_parses_choice()
    {
        string? authScheme = null;
        string? authParam = null;
        Uri? endpoint = null;

        using var client = new HttpClient(new StubHandler(req =>
        {
            endpoint = req.RequestUri;
            authScheme = req.Headers.Authorization?.Scheme;
            authParam = req.Headers.Authorization?.Parameter;
            return JsonResponse("""{"choices":[{"message":{"content":"Привіт"}}]}""");
        }));

        using var translator = new OpenAiCompatibleTranslator(
            () => new OpenAiOptions(TranslationProvider.Groq, "gsk_test_123", "", ""),
            client);

        var result = await translator.TranslateAsync("Hello", "English", "Ukrainian", CancellationToken.None);

        Assert.Equal("Привіт", result);
        Assert.Equal("https://api.groq.com/openai/v1/chat/completions", endpoint?.ToString());
        Assert.Equal("Bearer", authScheme);
        Assert.Equal("gsk_test_123", authParam);
    }

    [Fact]
    public async Task OpenAiCompatible_reports_invalid_key_on_401()
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("""{"error":{"message":"Invalid API key"}}""", Encoding.UTF8, "application/json"),
        }));

        using var translator = new OpenAiCompatibleTranslator(
            () => new OpenAiOptions(TranslationProvider.Gemini, "bad-key", "", ""),
            client);

        var ex = await Assert.ThrowsAsync<UserFacingException>(() =>
            translator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None));
        Assert.Contains("invalid or missing API key", ex.Message);
    }

    [Fact]
    public void Settings_validate_rejects_bad_email_and_custom_url()
    {
        var badEmail = new Settings { Source = "English", Target = "Russian", MyMemoryEmail = "not-an-email" };
        Assert.Throws<UserFacingException>(badEmail.Validate);

        var badUrl = new Settings
        {
            Source = "English",
            Target = "Russian",
            Provider = TranslationProvider.CustomOpenAi,
            CustomEndpoint = "ftp://localhost",
        };
        Assert.Throws<UserFacingException>(badUrl.Validate);
    }

    [Fact]
    public async Task MyMemory_decodes_html_entities_and_chunks_long_text()
    {
        var requests = 0;
        using var client = new HttpClient(new StubHandler(req =>
        {
            requests++;
            return JsonResponse("""{"responseStatus":200,"responseData":{"translatedText":"&quot;Частина&quot; &#39;1&#39;"}}""");
        }));

        var longText = new string('A', 350) + ". " + new string('B', 350) + ".";
        using var translator = new MyMemoryTranslator(client);
        var result = await translator.TranslateAsync(longText, "English", "Ukrainian", CancellationToken.None);

        Assert.Equal(2, requests);
        Assert.Equal("\"Частина\" '1' \"Частина\" '1'", result);
    }

    [Fact]
    public async Task MyMemory_distinguishes_daily_quota_from_query_length_error()
    {
        using var quotaClient = new HttpClient(new StubHandler(_ =>
            JsonResponse("""{"responseStatus":429,"responseDetails":"MYMEMORY WARNING: YOU USED ALL AVAILABLE FREE TRANSLATIONS FOR TODAY."}""")));
        using var quotaTranslator = new MyMemoryTranslator(quotaClient);
        var quotaEx = await Assert.ThrowsAsync<UserFacingException>(() =>
            quotaTranslator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None));
        Assert.Contains("daily limit reached", quotaEx.Message);

        using var lengthClient = new HttpClient(new StubHandler(_ =>
            JsonResponse("""{"responseStatus":"403","responseDetails":"QUERY LENGTH LIMIT EXCEEDED. MAX ALLOWED QUERY : 500 CHARS"}""")));
        using var lengthTranslator = new MyMemoryTranslator(lengthClient);
        var lengthEx = await Assert.ThrowsAsync<UserFacingException>(() =>
            lengthTranslator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None));
        Assert.Contains("too long", lengthEx.Message);
        Assert.DoesNotContain("daily limit", lengthEx.Message);
    }

    [Fact]
    public async Task OpenAiCompatible_supports_keyless_custom_endpoint_and_rejects_missing_key_for_cloud()
    {
        Uri? customUri = null;
        bool hadAuthHeader = true;
        using var customClient = new HttpClient(new StubHandler(req =>
        {
            customUri = req.RequestUri;
            hadAuthHeader = req.Headers.Authorization is not null;
            return JsonResponse("""{"choices":[{"message":{"content":"Локальный перевод"}}]}""");
        }));

        using var localTranslator = new OpenAiCompatibleTranslator(
            () => new OpenAiOptions(TranslationProvider.CustomOpenAi, "", "llama3.2", "http://localhost:11434/v1/chat/completions"),
            customClient);
        var localResult = await localTranslator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None);

        Assert.Equal("Локальный перевод", localResult);
        Assert.Equal("http://localhost:11434/v1/chat/completions", customUri?.ToString());
        Assert.False(hadAuthHeader);

        using var cloudTranslator = new OpenAiCompatibleTranslator(
            () => new OpenAiOptions(TranslationProvider.OpenRouter, "", "", ""),
            customClient);
        await Assert.ThrowsAsync<UserFacingException>(() =>
            cloudTranslator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None));
    }

    [Fact]
    public async Task MyMemory_explains_when_autodetect_matches_target_language()
    {
        using var client = new HttpClient(new StubHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"responseStatus":403,"responseDetails":"PLEASE SELECT TWO DISTINCT LANGUAGES"}""", Encoding.UTF8, "application/json"),
            }));
        using var translator = new MyMemoryTranslator(client);

        var ex = await Assert.ThrowsAsync<UserFacingException>(() =>
            translator.TranslateAsync("Hello", "Auto-detect", "English", CancellationToken.None));
        Assert.Contains("target language", ex.Message);
    }

    [Fact]
    public async Task OpenAiCompatible_sends_max_tokens_strips_spurious_newlines_and_checks_finish_reason()
    {
        string? requestBody = null;
        using var client = new HttpClient(new StubHandler(req =>
        {
            requestBody = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return JsonResponse("""{"choices":[{"finish_reason":"stop","message":{"content":"\nПривет, мир!\r\n"}}]}""");
        }));

        using var translator = new OpenAiCompatibleTranslator(
            () => new OpenAiOptions(TranslationProvider.Groq, "gsk_123", "", ""),
            client);

        var clean = await translator.TranslateAsync("Hello, world!", "English", "Russian", CancellationToken.None);
        Assert.Equal("Привет, мир!", clean);
        Assert.Contains("\"max_tokens\":", requestBody);

        Assert.Equal("Привет\n", OpenAiCompatibleTranslator.CleanModelOutput("Hello\n", "Привет\n"));

        using var cutOffClient = new HttpClient(new StubHandler(_ =>
            JsonResponse("""{"choices":[{"finish_reason":"length","message":{"content":"partial"}}]}""")));
        using var cutOffTranslator = new OpenAiCompatibleTranslator(
            () => new OpenAiOptions(TranslationProvider.Groq, "gsk_123", "", ""),
            cutOffClient);
        var ex = await Assert.ThrowsAsync<UserFacingException>(() =>
            cutOffTranslator.TranslateAsync("Hello", "English", "Russian", CancellationToken.None));
        Assert.Contains("token limit", ex.Message);
    }

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json"),
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
