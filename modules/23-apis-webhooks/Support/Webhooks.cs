using System;
using System.Collections.Generic;

namespace M23.ApisWebhooks.Support
{
    // Web-framework-neutral shapes. In ASP.NET Core you would fill WebhookRequest from HttpRequest,
    // in Web API 2 from HttpRequestMessage. The logic in between is the same, and it is what the
    // exercises are about. The module README shows both hosting variants.

    /// <summary>An incoming webhook call: its headers and its body EXACTLY as the bytes arrived.</summary>
    public sealed class WebhookRequest
    {
        public WebhookRequest(byte[] body, IDictionary<string, string> headers)
        {
            Body = body;
            Headers = new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);
        }

        public byte[] Body { get; }

        public IReadOnlyDictionary<string, string> Headers { get; }
    }

    /// <summary>Remembers which event ids were already accepted. In production: a table with a unique key.</summary>
    public interface IEventLog
    {
        /// <summary>Records the id. Returns false when it was recorded before (a duplicate delivery).</summary>
        bool TryAdd(string eventId);
    }

    public sealed class InMemoryEventLog : IEventLog
    {
        private readonly HashSet<string> _seen = new HashSet<string>();

        public bool TryAdd(string eventId)
        {
            lock (_seen) return _seen.Add(eventId);
        }
    }

    /// <summary>The work to do for an accepted event, done LATER by a background worker.</summary>
    public interface IWorkQueue
    {
        void Enqueue(string eventId, string eventType, string json);
    }

    public sealed class InMemoryWorkQueue : IWorkQueue
    {
        public List<(string EventId, string EventType, string Json)> Items { get; } = new List<(string, string, string)>();

        public void Enqueue(string eventId, string eventType, string json)
        {
            Items.Add((eventId, eventType, json));
        }
    }

    /// <summary>Somebody who asked to be told about events: where to send them and the shared secret.</summary>
    public sealed class Subscription
    {
        public Subscription(string id, string url, string secret)
        {
            Id = id;
            Url = url;
            Secret = secret;
            Active = true;
        }

        public string Id { get; }
        public string Url { get; }
        public string Secret { get; }
        public bool Active { get; set; }
    }
}
