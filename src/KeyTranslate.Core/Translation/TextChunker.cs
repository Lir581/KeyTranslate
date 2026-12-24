using System.Text;

namespace KeyTranslate.Core.Translation;

internal readonly record struct TextChunk(string Leading, string Body, string Trailing);

internal static class TextChunker
{
    public static List<TextChunk> Split(string text, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 16);
        var result = new List<TextChunk>();
        var position = 0;
        while (position < text.Length)
        {
            var leadingStart = position;
            while (position < text.Length && char.IsWhiteSpace(text[position])) position++;
            var leading = text[leadingStart..position];
            if (position >= text.Length)
            {
                if (result.Count > 0) result[^1] = result[^1] with { Trailing = result[^1].Trailing + leading };
                else result.Add(new TextChunk(leading, "", ""));
                break;
            }

            var end = Math.Min(text.Length, position + maxLength);
            if (end < text.Length) end = FindBreak(text, position, end);

            var bodyEnd = end;
            while (bodyEnd > position && char.IsWhiteSpace(text[bodyEnd - 1])) bodyEnd--;
            var trailingEnd = end;
            while (trailingEnd < text.Length && char.IsWhiteSpace(text[trailingEnd])) trailingEnd++;

            result.Add(new TextChunk(leading, text[position..bodyEnd], text[bodyEnd..trailingEnd]));
            position = trailingEnd;
        }
        return result;
    }

    private static int FindBreak(string text, int start, int limit)
    {
        var minimum = start + (limit - start) / 3;
        foreach (var predicate in new Func<int, bool>[]
                 {
                     i => text[i] == '\n',
                     i => text[i] is '.' or '!' or '?' or '。' or '！' or '？' or ';' && i + 1 < text.Length && char.IsWhiteSpace(text[i + 1]),
                     i => char.IsWhiteSpace(text[i]),
                 })
        {
            for (var i = limit - 1; i >= minimum; i--)
                if (predicate(i)) return i + 1;
        }
        return limit;
    }

    public static string Join(IEnumerable<TextChunk> chunks, IEnumerable<string> translatedBodies)
    {
        var builder = new StringBuilder();
        foreach (var (chunk, body) in chunks.Zip(translatedBodies))
            builder.Append(chunk.Leading).Append(body).Append(chunk.Trailing);
        return builder.ToString();
    }
}
