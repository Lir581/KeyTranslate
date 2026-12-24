using KeyTranslate.Core.Translation;

namespace KeyTranslate.Core.Tests;

public class TextChunkerTests
{
    [Fact]
    public void Short_text_is_a_single_chunk_with_whitespace_preserved()
    {
        var chunks = TextChunker.Split("  Hello world \n", 450);
        var chunk = Assert.Single(chunks);
        Assert.Equal("  ", chunk.Leading);
        Assert.Equal("Hello world", chunk.Body);
        Assert.Equal(" \n", chunk.Trailing);
    }

    [Fact]
    public void Long_text_is_split_under_limit_and_round_trips()
    {
        var sentence = "This is a fairly ordinary sentence for testing. ";
        var text = string.Concat(Enumerable.Repeat(sentence, 40)) + "\n\nSecond paragraph here.";

        var chunks = TextChunker.Split(text, 450);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.InRange(c.Body.Length, 1, 450));
        Assert.Equal(text, TextChunker.Join(chunks, chunks.Select(c => c.Body)));
    }

    [Fact]
    public void Prefers_sentence_boundaries()
    {
        var text = new string('a', 300) + ". " + new string('b', 300) + ".";
        var chunks = TextChunker.Split(text, 450);
        Assert.Equal(2, chunks.Count);
        Assert.EndsWith(".", chunks[0].Body);
    }

    [Fact]
    public void Text_without_breaks_is_hard_cut()
    {
        var text = new string('x', 1000);
        var chunks = TextChunker.Split(text, 450);
        Assert.Equal(text, string.Concat(chunks.Select(c => c.Body)));
        Assert.All(chunks, c => Assert.True(c.Body.Length <= 450));
    }
}
