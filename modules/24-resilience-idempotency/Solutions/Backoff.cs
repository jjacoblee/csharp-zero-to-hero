using System;

namespace M24.Resilience.Solutions
{
    /// <summary>How long to wait before the next attempt.</summary>
    public static class Backoff
    {
        // EXERCISE 1a: Exponential backoff. The wait doubles with every attempt and never
        //   exceeds maxDelay:
        //     attempt 1 -> baseDelay, attempt 2 -> 2 x baseDelay, attempt 3 -> 4 x baseDelay, ...
        //   attempt below 1 -> ArgumentOutOfRangeException.
        //   It must also work for attempt 1000 (no overflow, no exception): the answer is maxDelay.
        public static TimeSpan Exponential(int attempt, TimeSpan baseDelay, TimeSpan maxDelay)
        {
            if (attempt < 1) throw new ArgumentOutOfRangeException(nameof(attempt), "Attempts are counted from 1.");

            var delay = baseDelay;
            for (var i = 1; i < attempt && delay < maxDelay; i++)
            {
                delay = TimeSpan.FromTicks(delay.Ticks * 2);
            }

            return delay < maxDelay ? delay : maxDelay;
        }

        // EXERCISE 1b: "Full jitter". Pick a random wait between zero and the exponential delay:
        //     Exponential(attempt, baseDelay, maxDelay) x random
        //   `random` is a number from 0 (inclusive) to 1 (exclusive), handed in by the caller so
        //   that tests can choose it. Outside that range -> ArgumentOutOfRangeException.
        public static TimeSpan FullJitter(int attempt, TimeSpan baseDelay, TimeSpan maxDelay, double random)
        {
            if (random < 0 || random >= 1) throw new ArgumentOutOfRangeException(nameof(random), "Expected 0 <= random < 1.");

            var ceiling = Exponential(attempt, baseDelay, maxDelay);
            return TimeSpan.FromTicks((long)(ceiling.Ticks * random));
        }
    }
}
