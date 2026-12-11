using System;
using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json;

namespace M23.ApisWebhooks.Support
{
    // The data that travels to and from the orders API, and the errors the client can report.

    public sealed class Order
    {
        [JsonProperty("id")] public int Id { get; set; }
        [JsonProperty("product")] public string Product { get; set; }
        [JsonProperty("quantity")] public int Quantity { get; set; }
    }

    public sealed class NewOrder
    {
        public NewOrder(string product, int quantity)
        {
            Product = product;
            Quantity = quantity;
        }

        [JsonProperty("product")] public string Product { get; }
        [JsonProperty("quantity")] public int Quantity { get; }
    }

    /// <summary>The API answered with a status code the client did not expect.</summary>
    public class ApiException : Exception
    {
        public ApiException(HttpStatusCode statusCode, string body)
            : base("The API answered " + (int)statusCode + " " + statusCode + ".")
        {
            StatusCode = statusCode;
            Body = body;
        }

        public HttpStatusCode StatusCode { get; }

        /// <summary>The response body, for the log. Often it says exactly what was wrong.</summary>
        public string Body { get; }
    }

    /// <summary>The API refused the data (400 or 422) and said which fields are wrong.</summary>
    public sealed class ApiValidationException : ApiException
    {
        public ApiValidationException(HttpStatusCode statusCode, string body, IReadOnlyDictionary<string, string[]> errors)
            : base(statusCode, body)
        {
            Errors = errors;
        }

        /// <summary>Field name -> messages, e.g. "quantity" -> ["must be greater than 0"].</summary>
        public IReadOnlyDictionary<string, string[]> Errors { get; }
    }

    public enum DeliveryOutcome
    {
        /// <summary>The receiver answered 2xx.</summary>
        Delivered,
        /// <summary>It failed for now. Try again after <see cref="DeliveryResult.RetryAfter"/>.</summary>
        Retry,
        /// <summary>The receiver answered 410 Gone: it does not want these events any more.</summary>
        Gone,
        /// <summary>Too many failed attempts. Stop, and let a human look at it.</summary>
        GaveUp,
    }

    public sealed class DeliveryResult
    {
        public DeliveryResult(DeliveryOutcome outcome, TimeSpan? retryAfter = null)
        {
            Outcome = outcome;
            RetryAfter = retryAfter;
        }

        public DeliveryOutcome Outcome { get; }

        public TimeSpan? RetryAfter { get; }
    }
}
