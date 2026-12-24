namespace KeyTranslate.Core.Translation;

public interface ITranslator
{
    Task<string> TranslateAsync(string text, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken);
}
