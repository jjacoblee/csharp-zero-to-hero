using System;
using System.Text;
using M23.ApisWebhooks.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace M23.ApisWebhooks.Solutions
{
    /// <summary>
    /// The receiving end of a webhook, without any web framework: bytes and headers in, an HTTP
    /// status code out. A controller action (Web API 2) or an endpoint (ASP.NET Core) is a
    /// three-line wrapper around Handle. See the module README for both.
    /// </summary>
    public sealed class WebhookReceiver
    {
        public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

        private readonly string _secret;
        private readonly IEventLog _log;
        private readonly IWorkQueue _queue;
        private readonly Func<DateTimeOffset> _clock;

        public WebhookReceiver(string secret, IEventLog log, IWorkQueue queue, Func<DateTimeOffset> clock)
        {
            _secret = secret;
            _log = log;
            _queue = queue;
            _clock = clock;
        }

        // EXERCISE 5: Decide what to answer, in this order:
        //   1. No X-Signature header, or WebhookSignature.IsValid says no (tolerance: Tolerance,
        //      now: _clock())                                             -> 401
        //      Nothing of the body may be trusted, parsed or stored before this check passes.
        //   2. The body is not a JSON object with a text "id" and a text "type"   -> 400
        //   3. The id was seen before (_log.TryAdd returns false)          -> 200, and do nothing else.
        //      Senders deliver "at least once", so duplicates are normal, not an error.
        //   4. Otherwise put (id, type, the JSON text) on the queue        -> 202
        //      The real work happens later, in a worker. The sender gets its answer in milliseconds.
        public int Handle(WebhookRequest request)
        {
            if (!request.Headers.TryGetValue("X-Signature", out var signature)) return 401;
            if (!WebhookSignature.IsValid(request.Body, signature, _secret, _clock(), Tolerance)) return 401;

            var json = Encoding.UTF8.GetString(request.Body);
            string id;
            string type;
            try
            {
                var body = JObject.Parse(json);
                id = body["id"]?.Type == JTokenType.String ? (string)body["id"] : null;
                type = body["type"]?.Type == JTokenType.String ? (string)body["type"] : null;
            }
            catch (JsonException)
            {
                return 400;
            }

            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(type)) return 400;

            if (!_log.TryAdd(id)) return 200;

            _queue.Enqueue(id, type, json);
            return 202;
        }
    }
}
