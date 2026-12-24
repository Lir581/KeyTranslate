using KeyTranslate.Core.Platform;
using KeyTranslate.Core.Translation;

namespace KeyTranslate.Core;

public enum StatusKind
{
    Ok,
    Working,
    Error,
}

public readonly record struct Status(string Text, StatusKind Kind);
public readonly record struct TranslationPopup(string TranslatedText, string Subtitle);

public sealed class TranslationController(ITranslator translator, ISelectionReplacer selection, Func<Settings> settings)
{
    private CancellationTokenSource? idleDelay;
    private CancellationTokenSource? operation;

    public event EventHandler<Status>? StatusChanged;
    public event EventHandler<TranslationPopup>? PopupRequested;

    public bool IsBusy => operation is not null;

    public void NotifyTyping()
    {
        var current = settings();
        if (IsBusy || !current.AutoTranslate) return;

        idleDelay?.Cancel();
        var cts = new CancellationTokenSource();
        idleDelay = cts;
        var strings = UiStrings.For(current.UiLanguage);
        Report(strings.StatusTypingDetected(current.DelaySeconds), StatusKind.Working);
        _ = TranslateAfterPauseAsync(TimeSpan.FromSeconds(current.DelaySeconds), cts);
    }

    public void CancelPendingAutoTranslate(bool restoreReadyStatus = false)
    {
        var hadPending = idleDelay is not null;
        idleDelay?.Cancel();
        if (hadPending && restoreReadyStatus && !IsBusy)
        {
            var current = settings();
            if (current.LanguagesConfigured)
                Report(UiStrings.For(current.UiLanguage).StatusAutoTurnedOn(current.DelaySeconds), StatusKind.Ok);
        }
    }

    public void CancelCurrentOperation()
    {
        idleDelay?.Cancel();
        operation?.Cancel();
    }

    private async Task TranslateAfterPauseAsync(TimeSpan delay, CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(delay, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (ReferenceEquals(idleDelay, cts)) idleDelay = null;
            cts.Dispose();
        }
        if (settings().AutoTranslate && !IsBusy)
            await RunAsync(SelectionMode.AutoSelectParagraph);
    }

    public async Task TriggerManualAsync(bool replaceInPlace)
    {
        CancelPendingAutoTranslate();
        if (operation is { } running)
        {
            running.Cancel();
            return;
        }
        await RunAsync(replaceInPlace ? SelectionMode.ReplaceInPlace : SelectionMode.ReadOnlyPopup);
    }

    public Task TranslateSelectionAsync(bool selectParagraph = false) =>
        IsBusy
            ? Task.CompletedTask
            : RunAsync(selectParagraph ? SelectionMode.AutoSelectParagraph : SelectionMode.ReplaceInPlace);

    private async Task RunAsync(SelectionMode mode)
    {
        if (IsBusy) return;
        var current = settings();
        var strings = UiStrings.For(current.UiLanguage);
        if (!current.LanguagesConfigured)
        {
            Report(strings.StatusChooseLanguages, StatusKind.Error);
            return;
        }

        using var cts = new CancellationTokenSource();
        operation = cts;
        Report(strings.StatusTranslating, StatusKind.Working);
        try
        {
            var result = await selection.ProcessSelectionAsync(
                (text, ct) => translator.TranslateAsync(text, current.Source, current.Target, ct),
                mode,
                cts.Token);

            strings = UiStrings.For(settings().UiLanguage);
            if (result.SkippedSilently)
            {
                Report(strings.StatusSkippedProtected, StatusKind.Ok);
                return;
            }

            if (result.WasReplaced)
            {
                Report(strings.StatusTranslated(current.Source, current.Target), StatusKind.Ok);
            }
            else
            {
                var subtitle = string.IsNullOrWhiteSpace(result.FallbackReason)
                    ? $"{current.Source} → {current.Target}"
                    : $"{current.Source} → {current.Target} · {result.FallbackReason}";
                PopupRequested?.Invoke(this, new TranslationPopup(result.TranslatedText, subtitle));
                Report(strings.StatusShownInPopup(current.Source, current.Target), StatusKind.Ok);
            }
        }
        catch (UserFacingException e)
        {
            Report(e.Message, StatusKind.Error);
        }
        catch (OperationCanceledException)
        {
            Report(UiStrings.For(settings().UiLanguage).StatusCanceled, StatusKind.Error);
        }
        catch (Exception e)
        {
            Report($"Unexpected error: {e.Message}", StatusKind.Error);
        }
        finally
        {
            operation = null;
        }
    }

    public void Report(string text, StatusKind kind) => StatusChanged?.Invoke(this, new Status(text, kind));
}
