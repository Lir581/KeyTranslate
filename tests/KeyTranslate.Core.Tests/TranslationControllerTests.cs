using KeyTranslate.Core;
using KeyTranslate.Core.Platform;
using KeyTranslate.Core.Translation;

namespace KeyTranslate.Core.Tests;

public class TranslationControllerTests
{
    [Fact]
    public async Task Reports_error_when_languages_not_configured()
    {
        var statuses = new List<Status>();
        var replacer = new FakeReplacer("hello");
        var translator = new FakeTranslator((t, _, _) => Task.FromResult(t.ToUpperInvariant()));
        var controller = new TranslationController(translator, replacer, () => new Settings());
        controller.StatusChanged += (_, s) => statuses.Add(s);

        await controller.TranslateSelectionAsync();

        Assert.Equal(0, replacer.Calls);
        var status = Assert.Single(statuses);
        Assert.Equal(StatusKind.Error, status.Kind);
        Assert.Contains("Choose source and target languages", status.Text);
    }

    [Fact]
    public async Task Manual_translation_transforms_selection_and_reports_ok()
    {
        var statuses = new List<Status>();
        var replacer = new FakeReplacer("Good morning");
        var translator = new FakeTranslator((t, src, dst) => Task.FromResult($"[{src}->{dst}] {t}"));
        var settings = new Settings { Source = "English", Target = "Ukrainian" };
        var controller = new TranslationController(translator, replacer, () => settings);
        controller.StatusChanged += (_, s) => statuses.Add(s);

        await controller.TranslateSelectionAsync();

        Assert.Equal(1, replacer.Calls);
        Assert.Equal(SelectionMode.ReplaceInPlace, replacer.LastMode);
        Assert.Equal("[English->Ukrainian] Good morning", replacer.ReplacedText);
        Assert.Equal(StatusKind.Working, statuses[0].Kind);
        Assert.Equal(StatusKind.Ok, statuses[^1].Kind);
    }

    [Fact]
    public async Task Pressing_manual_hotkey_again_cancels_inflight_translation()
    {
        var statuses = new List<Status>();
        var started = new TaskCompletionSource();
        var replacer = new FakeReplacer("hello");
        var translator = new FakeTranslator(async (_, _, _, ct) =>
        {
            started.SetResult();
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return "unreachable";
        });
        var settings = new Settings { Source = "English", Target = "Russian" };
        var controller = new TranslationController(translator, replacer, () => settings);
        controller.StatusChanged += (_, s) => statuses.Add(s);

        var first = controller.TriggerManualAsync(replaceInPlace: true);
        await started.Task;
        Assert.True(controller.IsBusy);

        await controller.TriggerManualAsync(replaceInPlace: true);
        await first;

        Assert.False(controller.IsBusy);
        Assert.Equal(1, replacer.Calls);
        Assert.Equal(StatusKind.Error, statuses[^1].Kind);
        Assert.Contains("canceled", statuses[^1].Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Fallback_or_readonly_mode_raises_PopupRequested_without_losing_translation()
    {
        var popups = new List<TranslationPopup>();
        var replacer = new FakeReplacer("Read-only article text", wasReplaced: false, fallbackReason: "Read-only field");
        var translator = new FakeTranslator((t, _, _) => Task.FromResult("Переклад статті"));
        var settings = new Settings { Source = "English", Target = "Ukrainian" };
        var controller = new TranslationController(translator, replacer, () => settings);
        controller.PopupRequested += (_, p) => popups.Add(p);

        await controller.TriggerManualAsync(replaceInPlace: true);

        var popup = Assert.Single(popups);
        Assert.Equal("Переклад статті", popup.TranslatedText);
        Assert.Contains("English → Ukrainian", popup.Subtitle);
        Assert.Contains("Read-only field", popup.Subtitle);
    }

    [Fact]
    public async Task Protected_window_skip_does_not_open_popup_or_report_error()
    {
        var statuses = new List<Status>();
        var popups = new List<TranslationPopup>();
        var replacer = new FakeReplacer("ignored") { ReturnSkipped = true };
        var translator = new FakeTranslator((_, _, _) => Task.FromResult("unused"));
        var settings = new Settings { Source = "English", Target = "Russian", AutoTranslate = true };
        var controller = new TranslationController(translator, replacer, () => settings);
        controller.StatusChanged += (_, s) => statuses.Add(s);
        controller.PopupRequested += (_, p) => popups.Add(p);

        await controller.TranslateSelectionAsync(selectParagraph: true);

        Assert.Empty(popups);
        Assert.Equal(StatusKind.Ok, statuses[^1].Kind);
    }

    [Fact]
    public async Task Surfaces_user_facing_exception_as_error_status()
    {
        var statuses = new List<Status>();
        var replacer = new FakeReplacer("hello");
        var translator = new FakeTranslator((_, _, _) => throw new UserFacingException("Quota exceeded"));
        var settings = new Settings { Source = "English", Target = "Russian" };
        var controller = new TranslationController(translator, replacer, () => settings);
        controller.StatusChanged += (_, s) => statuses.Add(s);

        await controller.TranslateSelectionAsync();

        Assert.False(controller.IsBusy);
        Assert.Equal(StatusKind.Error, statuses[^1].Kind);
        Assert.Equal("Quota exceeded", statuses[^1].Text);
    }

    [Fact]
    public async Task Auto_translate_debounces_rapid_typing_and_Enter_cancels_timer_and_restores_ready_status()
    {
        var statuses = new List<Status>();
        var replacer = new FakeReplacer("Paragraph text");
        var translator = new FakeTranslator((t, _, _) => Task.FromResult("Перевод: " + t));
        var settings = new Settings { Source = "English", Target = "Russian", AutoTranslate = true, DelaySeconds = 1 };
        var controller = new TranslationController(translator, replacer, () => settings);
        controller.StatusChanged += (_, s) => statuses.Add(s);

        var ct = TestContext.Current.CancellationToken;
        controller.NotifyTyping();
        Assert.Equal(StatusKind.Working, statuses[^1].Kind);

        await Task.Delay(150, ct);
        controller.NotifyTyping();
        controller.CancelPendingAutoTranslate(restoreReadyStatus: true);
        Assert.Equal(StatusKind.Ok, statuses[^1].Kind);

        await Task.Delay(1150, ct);
        Assert.Equal(0, replacer.Calls);

        controller.NotifyTyping();
        await Task.Delay(1300, ct);
        Assert.Equal(1, replacer.Calls);
        Assert.Equal(SelectionMode.AutoSelectParagraph, replacer.LastMode);
        Assert.Equal("Перевод: Paragraph text", replacer.ReplacedText);
    }

    private sealed class FakeReplacer(string initialText, bool wasReplaced = true, string? fallbackReason = null) : ISelectionReplacer
    {
        public int Calls { get; private set; }
        public SelectionMode LastMode { get; private set; }
        public string? ReplacedText { get; private set; }
        public bool ReturnSkipped { get; set; }

        public async Task<SelectionResult> ProcessSelectionAsync(
            Func<string, CancellationToken, Task<string>> transform,
            SelectionMode mode,
            CancellationToken cancellationToken)
        {
            Calls++;
            LastMode = mode;
            if (ReturnSkipped) return SelectionResult.Skipped;
            ReplacedText = await transform(initialText, cancellationToken);
            var replaced = mode != SelectionMode.ReadOnlyPopup && wasReplaced;
            return new SelectionResult(ReplacedText, replaced, fallbackReason);
        }
    }

    private sealed class FakeTranslator : ITranslator
    {
        private readonly Func<string, string, string, CancellationToken, Task<string>> fn;

        public FakeTranslator(Func<string, string, string, Task<string>> simple)
            => fn = (text, src, dst, _) => simple(text, src, dst);

        public FakeTranslator(Func<string, string, string, CancellationToken, Task<string>> withToken)
            => fn = withToken;

        public Task<string> TranslateAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken) =>
            fn(text, sourceLanguage, targetLanguage, cancellationToken);
    }
}
