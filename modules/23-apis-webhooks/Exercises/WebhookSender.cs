using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using M23.ApisWebhooks.Support;

namespace M23.ApisWebhooks.Exercises
{
    /// <summary>The sending end: your system tells subscribers that something happened.</summary>
    public sealed class WebhookSender
    {
        // How long to wait before attempt 2, 3, 4 and 5. After the 5th failed attempt: give up.
        private static readonly TimeSpan[] RetryDelays =
        {
            TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2),
        };

        private readonly HttpClient _http;
        private readonly Func<DateTimeOffset> _clock;

        public WebhookSender(HttpClient http, Func<DateTimeOffset> clock)
        {
            _http = http;
            _clock = clock;
        }

        // EXERCISE 6: Make ONE delivery attempt (number `attempt`, starting at 1) and say what
        //   should happen next. POST the JSON (UTF-8, Content-Type application/json) to the
        //   subscription's Url with the headers
        //       X-Event-Id, X-Event-Type, and X-Signature = WebhookSignature.Sign(body bytes,
        //       subscription.Secret, _clock() as Unix seconds)
        //   Then:
        //     any 2xx status                 -> Delivered
        //     410 Gone                       -> set subscription.Active = false, return Gone
        //     any other status, a network error (HttpRequestException) or a timeout
        //     (TaskCanceledException while ct was NOT cancelled)
        //                                    -> Retry with RetryDelays[attempt - 1],
        //                                       or GaveUp when attempt is 5 or more
        //   If ct itself was cancelled, let the OperationCanceledException through.
        public async Task<DeliveryResult> DeliverAsync(Subscription subscription, string eventId, string eventType, string json, int attempt, CancellationToken ct = default(CancellationToken))
        {
            throw new NotImplementedException("TODO");
        }
    }
}
