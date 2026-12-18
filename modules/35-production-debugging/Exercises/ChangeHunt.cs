using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Exercises
{
    /// <summary>"What changed?" is the first question of every incident. Then: which change?</summary>
    public static class ChangeHunt
    {
        // EXERCISE 5a: The changes between the last time it worked and the first time it failed.
        //   - lastGood < At <= firstBad (a change at the moment it last worked did not break it).
        //   - Oldest first. lastGood after firstBad: ArgumentException.
        public static IReadOnlyList<ChangeRecord> Between(IEnumerable<ChangeRecord> changes, DateTime lastGood, DateTime firstBad)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 5b: Bisect. versions[0] is known good, the last one is known bad (the caller checked).
        //   Find the index of the FIRST bad version with as few isBad calls as possible: test the
        //   middle of the range still in doubt, and halve it each time. 1,000 versions take 10 tests.
        //   - Fewer than 2 versions: ArgumentException.
        //   Rolling the plant back and forth costs a test run each time; that is why the count matters.
        public static int FirstBad<T>(IReadOnlyList<T> versions, Func<T, bool> isBad)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
