using M15.Performance.Support;

namespace M15.Performance.Tests;

public class SpanOpsTests
{
    [Theory]
    [InlineData("", 0)]
    [InlineData("   \t\n ", 0)]
    [InlineData("hello", 1)]
    [InlineData("  the quick\tbrown\r\nfox  ", 4)]
    [InlineData("a b c d e", 5)]
    public void Ex1_CountWords(string text, int expected) => Assert.Equal(expected, SpanOps.CountWords(text));

    [Fact]
    public void Ex1_CountWords_does_not_allocate()
    {
        var text = string.Join(' ', Enumerable.Repeat("lorem ipsum dolor", 200));

        Assert.Equal(600, SpanOps.CountWords(text));
        Assert.Equal(0, Measure.AllocatedBytes(() => SpanOps.CountWords(text)));
    }

    [Fact]
    public void Ex2_TryParseCsvInts_fills_the_buffer()
    {
        Span<int> buffer = stackalloc int[8];

        Assert.True(SpanOps.TryParseCsvInts("1, 22 ,333,-4", buffer, out var written));
        Assert.Equal(4, written);
        Assert.Equal([1, 22, 333, -4], buffer[..written]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Ex2_TryParseCsvInts_accepts_an_empty_line(string line)
    {
        Assert.True(SpanOps.TryParseCsvInts(line, new int[2], out var written));
        Assert.Equal(0, written);
    }

    [Theory]
    [InlineData("1,x,3")]
    [InlineData("1,,3")]
    [InlineData("1,2,3,")]
    [InlineData("1.5")]
    public void Ex2_TryParseCsvInts_rejects_bad_values(string line)
    {
        Assert.False(SpanOps.TryParseCsvInts(line, new int[8], out var written));
        Assert.Equal(0, written);
    }

    [Fact]
    public void Ex2_TryParseCsvInts_rejects_a_buffer_that_is_too_small()
    {
        Assert.False(SpanOps.TryParseCsvInts("1,2,3", new int[2], out var written));
        Assert.Equal(0, written);
        Assert.True(SpanOps.TryParseCsvInts("1,2,3", new int[3], out _));
    }

    [Fact]
    public void Ex2_TryParseCsvInts_does_not_allocate()
    {
        var line = string.Join(",", Enumerable.Range(0, 100));
        var buffer = new int[100];

        Assert.Equal(0, Measure.AllocatedBytes(() => SpanOps.TryParseCsvInts(line, buffer, out _)));
    }

    [Fact]
    public void Ex3_ToHex()
    {
        Assert.Equal("", SpanOps.ToHex([]));
        Assert.Equal("00ff1a", SpanOps.ToHex([0x00, 0xFF, 0x1A]));
        Assert.Equal("deadbeef", SpanOps.ToHex([0xDE, 0xAD, 0xBE, 0xEF]));
    }

    [Fact]
    public void Ex3_ToHex_allocates_only_the_result()
    {
        var bytes = new byte[512];
        Random.Shared.NextBytes(bytes);
        var resultSize = 22 + 2 * 1024;   // string header + 1024 UTF-16 chars

        var allocated = Measure.AllocatedBytes(() => SpanOps.ToHex(bytes));

        Assert.Equal(Convert.ToHexStringLower(bytes), SpanOps.ToHex(bytes));
        Assert.InRange(allocated, 1, resultSize + 16);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("hello", "hello")]
    [InlineData("  hello \t\n  world  ", "hello world")]
    [InlineData("a  b   c", "a b c")]
    public void Ex4_NormalizeWhitespace(string input, string expected) =>
        Assert.Equal(expected, SpanOps.NormalizeWhitespace(input));

    [Theory]
    [InlineData(20)]      // stackalloc path
    [InlineData(5_000)]   // ArrayPool path
    public void Ex4_NormalizeWhitespace_allocates_only_the_result(int words)
    {
        var input = "  " + string.Join("   ", Enumerable.Repeat("word", words)) + "  ";
        var expected = string.Join(" ", Enumerable.Repeat("word", words));
        var resultSize = 22 + 2 * expected.Length;

        var allocated = Measure.AllocatedBytes(() => SpanOps.NormalizeWhitespace(input));

        Assert.Equal(expected, SpanOps.NormalizeWhitespace(input));
        Assert.InRange(allocated, 1, resultSize + 16);
    }

    [Theory]
    [InlineData("hello-world", true)]
    [InlineData("a", true)]
    [InlineData("post-42", true)]
    [InlineData("", false)]
    [InlineData("-leading", false)]
    [InlineData("trailing-", false)]
    [InlineData("Upper", false)]
    [InlineData("with space", false)]
    [InlineData("ünïcode", false)]
    public void Ex5_IsValidSlug(string slug, bool expected) => Assert.Equal(expected, SpanOps.IsValidSlug(slug));

    [Fact]
    public void Ex5_IsValidSlug_does_not_allocate() =>
        Assert.Equal(0, Measure.AllocatedBytes(() => SpanOps.IsValidSlug("a-perfectly-fine-slug-2026")));
}
