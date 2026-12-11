using System;
using System.Net;

namespace M24.Resilience.Support
{
    /// <summary>The remote system answered, with a status that is not a success.</summary>
    public class ApiException : Exception
    {
        public ApiException(HttpStatusCode statusCode, TimeSpan? retryAfter = null)
            : base("The API answered " + (int)statusCode + ".")
        {
            StatusCode = statusCode;
            RetryAfter = retryAfter;
        }

        public HttpStatusCode StatusCode { get; }

        /// <summary>What the server's Retry-After header asked for, if it sent one.</summary>
        public TimeSpan? RetryAfter { get; }
    }
}
