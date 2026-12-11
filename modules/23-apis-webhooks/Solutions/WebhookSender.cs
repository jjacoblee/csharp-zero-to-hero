using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using M23.ApisWebhooks.Support;

namespace M23.ApisWebhooks.Solutions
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
            var body = Encoding.UTF8.GetBytes(json);

            using (var request = new HttpRequestMessage(HttpMethod.Post, subscription.Url))
            {
                request.Content = new ByteArrayContent(body);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
                request.Headers.Add("X-Event-Id", eventId);
                request.Headers.Add("X-Event-Type", eventType);
                request.Headers.Add("X-Signature", WebhookSignature.Sign(body, subscription.Secret, _clock().ToUnixTimeSeconds()));

                try
                {
                    using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
                    {
                        if (response.IsSuccessStatusCode) return new DeliveryResult(DeliveryOutcome.Delivered);

                        if (response.StatusCode == HttpStatusCode.Gone)
                        {
                            subscription.Active = false;
                            return new DeliveryResult(DeliveryOutcome.Gone);
                        }
                    }
                }
                catch (HttpRequestException)
                {
                    // could not connect, DNS failure, connection dropped: try again later
                }
                catch (TaskCanceledException) when (!ct.IsCancellationRequested)
                {
                    // HttpClient reports its own timeout as a cancellation: try again later
                }
            }

            if (attempt > RetryDelays.Length) return new DeliveryResult(DeliveryOutcome.GaveUp);
            return new DeliveryResult(DeliveryOutcome.Retry, RetryDelays[attempt - 1]);
        }
    }
}
