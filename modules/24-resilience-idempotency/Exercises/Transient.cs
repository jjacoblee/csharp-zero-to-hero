using System;
using System.Net.Http;
using M24.Resilience.Support;

namespace M24.Resilience.Exercises
{
    /// <summary>Decides which failures are worth another attempt.</summary>
    public static class Transient
    {
        // EXERCISE 2a: Is this failure "transient", meaning it may go away by itself?
        //     HttpRequestException, TimeoutException          -> true   (network trouble, too slow)
        //     OperationCanceledException (and its subclass
        //       TaskCanceledException)                        -> true   (this is how HttpClient reports
        //                                                               its timeout; whether the CALLER
        //                                                               cancelled is checked by the retry loop)
        //     ApiException with status 408, 429, 500, 502,
        //       503 or 504                                    -> true
        //     ApiException with any other status              -> false  (the request is wrong: fix it)
        //     everything else, and null                       -> false  (a bug does not heal by retrying)
        public static bool IsTransient(Exception error)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2b: The server may say how long to wait (ApiException.RetryAfter, from its
        //   Retry-After header). Return the LONGER of that and the delay we planned ourselves.
        //   For any other error, or no RetryAfter: the planned delay.
        public static TimeSpan DelayFor(Exception error, TimeSpan planned)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
