using System;
using System.Net.Http;
using M24.Resilience.Support;

namespace M24.Resilience.Solutions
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
            switch (error)
            {
                case HttpRequestException _:
                case TimeoutException _:
                case OperationCanceledException _:
                    return true;

                case ApiException api:
                    var status = (int)api.StatusCode;
                    return status == 408 || status == 429 || status == 500 || status == 502 || status == 503 || status == 504;

                default:
                    return false;
            }
        }

        // EXERCISE 2b: The server may say how long to wait (ApiException.RetryAfter, from its
        //   Retry-After header). Return the LONGER of that and the delay we planned ourselves.
        //   For any other error, or no RetryAfter: the planned delay.
        public static TimeSpan DelayFor(Exception error, TimeSpan planned)
        {
            if (error is ApiException api && api.RetryAfter.HasValue && api.RetryAfter.Value > planned)
            {
                return api.RetryAfter.Value;
            }

            return planned;
        }
    }
}
