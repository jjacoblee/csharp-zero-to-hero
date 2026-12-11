using System.Buffers;
using System.Collections.Frozen;
using System.Text;
using M15.Performance.Support;

namespace M15.Performance.Examples;

public class AllocationTour(ITestOutputHelper output)
{
    private const string Line = "2026-12-10,GET,/tasks/42,200,13ms";

    [Fact]
    public void Substring_allocates_a_span_is_just_a_window()
    {
        var withSubstring = Measure.AllocatedBytes(() => _ = Line.Substring(11, 3));          // new string each time
        var withSpan = Measure.AllocatedBytes(() => { ReadOnlySpan<char> s = Line.AsSpan(11, 3); _ = s.Length; });

        output.WriteLine($"Substring: {withSubstring} B, AsSpan: {withSpan} B");
        Assert.True(withSubstring > 0);
        Assert.Equal(0, withSpan);          // (pointer, length) on the stack. No copy, no garbage.
        Assert.True(Line.AsSpan(11, 3).SequenceEqual("GET"));
    }

    [Fact]
    public void Spans_parse_without_intermediate_strings()
    {
        static int StatusOf(ReadOnlySpan<char> line)
        {
            var field = 0;
            foreach (var range in line.Split(','))     // yields Ranges, not strings
            {
                if (field++ == 3) return int.Parse(line[range]);   // int.Parse has a span overload
            }
            return -1;
        }

        Assert.Equal(200, StatusOf(Line));
        Assert.Equal(0, Measure.AllocatedBytes(() => StatusOf(Line)));
        Assert.True(Measure.AllocatedBytes(() => _ = int.Parse(Line.Split(',')[3])) > 100);   // an array + 5 strings
    }

    [Fact]
    public void String_concatenation_in_a_loop_is_quadratic()
    {
        var concat = Measure.AllocatedBytes(() =>
        {
            var s = "";
            for (var i = 0; i < 200; i++) s += "x";       // 200 strings, each one char longer
        });

        var builder = Measure.AllocatedBytes(() =>
        {
            var sb = new StringBuilder();
            for (var i = 0; i < 200; i++) sb.Append('x');
            _ = sb.ToString();
        });

        output.WriteLine($"+=: {concat} B, StringBuilder: {builder} B");
        Assert.True(concat > builder * 5);
    }

    private object? _escapes;   // storing the box in a field stops the JIT from optimizing it away
    private int _answer = 42;

    [Fact]
    public void Boxing_is_a_hidden_allocation()
    {
        var boxed = Measure.AllocatedBytes(() => _escapes = _answer);                     // int -> object: a heap allocation
        var generic = Measure.AllocatedBytes(() => _ = EqualityComparer<int>.Default.Equals(_answer, 42));

        Assert.Equal(24, boxed);     // object header + method table pointer + the int, padded
        Assert.Equal(0, generic);    // generics over value types never box
        Assert.Equal(42, _escapes);
    }

    private struct PointStruct { public double X, Y; }
    private sealed class PointClass { public double X, Y; }

    [Fact]
    public void Arrays_of_structs_are_one_block_of_memory()
    {
        var structs = Measure.AllocatedBytes(() => _ = new PointStruct[1000]);
        var classes = Measure.AllocatedBytes(() =>
        {
            var points = new PointClass[1000];
            for (var i = 0; i < points.Length; i++) points[i] = new PointClass();
        });

        output.WriteLine($"struct[]: {structs} B in 1 object, class[]: {classes} B in 1001 objects");
        Assert.True(classes > structs * 2);   // plus pointer chasing instead of a cache-friendly scan
    }

    [Fact]
    public void Stackalloc_and_ArrayPool_for_temporary_buffers()
    {
        var stack = Measure.AllocatedBytes(() =>
        {
            Span<byte> buffer = stackalloc byte[256];    // freed when the method returns. Keep it small (<= ~1 KB).
            buffer.Fill(1);
        });

        var pooled = Measure.AllocatedBytes(() =>
        {
            var buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);   // may be LARGER than asked
            try { buffer.AsSpan(0, 64 * 1024).Fill(1); }
            finally { ArrayPool<byte>.Shared.Return(buffer); }     // always return, in finally
        });

        var fresh = Measure.AllocatedBytes(() => _ = new byte[64 * 1024]);

        Assert.Equal(0, stack);
        Assert.Equal(0, pooled);
        Assert.True(fresh >= 64 * 1024);
    }

    [Fact]
    public void LINQ_is_convenient_not_free()
    {
        int[] numbers = [.. Enumerable.Range(0, 100)];

        var linq = Measure.AllocatedBytes(() => _ = numbers.Where(n => n % 2 == 0).Select(n => n * 2).Sum());
        var loop = Measure.AllocatedBytes(() =>
        {
            var sum = 0;
            foreach (var n in numbers) if (n % 2 == 0) sum += n * 2;
            _ = sum;
        });

        output.WriteLine($"LINQ: {linq} B, loop: {loop} B");
        Assert.True(linq > 0);     // iterator objects. Irrelevant in 99% of code; visible on a hot path.
        Assert.Equal(0, loop);
    }

    [Fact]
    public void Collections_built_once_and_read_forever()
    {
        // Frozen collections trade slow construction for the fastest possible lookups.
        var statuses = new Dictionary<int, string> { [200] = "OK", [404] = "Not Found" }.ToFrozenDictionary();

        // SearchValues precomputes a vectorized "is any of these characters in here?" search.
        var separators = SearchValues.Create(",;|");

        Assert.Equal("OK", statuses[200]);
        Assert.Equal(10, Line.AsSpan().IndexOfAny(separators));
    }
}
