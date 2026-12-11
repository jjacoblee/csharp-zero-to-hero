using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using M15.Performance.Solutions;

// Always Release, never under a debugger:
//   dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter "*"
//   dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter "*Hex*"
//   add  --job short  for a quicker, less precise run
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

[MemoryDiagnoser]   // adds the Allocated column and Gen0/1/2 collections
public class CountWordsBenchmarks
{
    private string _text = "";

    [Params(100, 10_000)]
    public int Words { get; set; }

    [GlobalSetup]
    public void Setup() => _text = string.Join(' ', Enumerable.Repeat("lorem", Words));

    [Benchmark(Baseline = true)]
    public int Split() => _text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    [Benchmark]
    public int Span() => SpanOps.CountWords(_text);
}

[MemoryDiagnoser]
public class HexBenchmarks
{
    private readonly byte[] _bytes = new byte[256];

    [GlobalSetup]
    public void Setup() => new Random(42).NextBytes(_bytes);

    [Benchmark(Baseline = true)]
    public string StringBuilderAppendFormat()
    {
        var sb = new StringBuilder(_bytes.Length * 2);
        foreach (var b in _bytes) sb.Append(b.ToString("x2"));
        return sb.ToString();
    }

    [Benchmark]
    public string StringCreate() => SpanOps.ToHex(_bytes);

    [Benchmark]
    public string Bcl() => Convert.ToHexStringLower(_bytes);   // vectorized: the one to use in real code
}

[MemoryDiagnoser]
public class CsvBenchmarks
{
    private readonly string _line = string.Join(",", Enumerable.Range(0, 64));
    private readonly int[] _buffer = new int[64];

    [Benchmark(Baseline = true)]
    public int SplitAndParse()
    {
        var parts = _line.Split(',');
        var sum = 0;
        foreach (var part in parts) sum += int.Parse(part);
        return sum;
    }

    [Benchmark]
    public int SpanParse()
    {
        SpanOps.TryParseCsvInts(_line, _buffer, out var written);
        var sum = 0;
        foreach (var value in _buffer.AsSpan(0, written)) sum += value;
        return sum;
    }
}
