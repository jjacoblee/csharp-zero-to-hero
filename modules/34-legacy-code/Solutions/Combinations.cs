using System;
using System.Collections.Generic;
using System.Linq;

namespace M34.LegacyCode.Solutions
{
    /// <summary>
    /// Inputs for a golden master. A handful of hand-picked orders misses the corners where old code
    /// hides its surprises; every combination of a few values per field, with values placed right at
    /// the limits the code checks, finds them.
    /// </summary>
    public static class Combinations
    {
        // EXERCISE 2a: Every combination of one value from each list, in order: the first list
        //   changes slowest. Of([1,2], ["a","b"]) gives (1,a) (1,b) (2,a) (2,b).
        //   An empty list means no combinations at all.
        public static IEnumerable<Tuple<A, B, C>> Of<A, B, C>(IEnumerable<A> first, IEnumerable<B> second, IEnumerable<C> third)
        {
            var bs = second.ToList();
            var cs = third.ToList();
            foreach (var a in first)
            {
                foreach (var b in bs)
                {
                    foreach (var c in cs)
                    {
                        yield return Tuple.Create(a, b, c);
                    }
                }
            }
        }

        // EXERCISE 2b: Values just below, at, and just above each limit: limit - step, limit, limit + step.
        //   Sorted from small to large, without duplicates. Around([0.5, 30], 0.01) gives
        //   0.49, 0.5, 0.51, 29.99, 30, 30.01. Off-by-one bugs live exactly there (> or >=?).
        public static IReadOnlyList<decimal> Around(IEnumerable<decimal> limits, decimal step)
        {
            return limits
                .SelectMany(limit => new[] { limit - step, limit, limit + step })
                .Distinct()
                .OrderBy(value => value)
                .ToList();
        }
    }
}
