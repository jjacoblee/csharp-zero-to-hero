namespace M15.Performance.Support;

public static class Measure
{
    /// <summary>
    /// Bytes allocated on the managed heap by <paramref name="action"/> on this thread. Runs it once
    /// first so one-time costs (JIT, static initialization, cached delegates) are not counted.
    /// Deterministic, unlike timing: ideal for "this must not allocate" tests.
    /// </summary>
    public static long AllocatedBytes(Action action)
    {
        action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
