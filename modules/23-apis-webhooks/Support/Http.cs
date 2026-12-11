using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace M23.ApisWebhooks.Support
{
    /// <summary>What the fake server saw: one entry per request your code sent.</summary>
    public sealed class RecordedRequest
    {
        public HttpMethod Method { get; set; }
        public Uri Uri { get; set; }
        public string Body { get; set; }
        public Dictionary<string, string> Headers { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A stand-in for the network. HttpClient sends every request through an HttpMessageHandler;
    /// give it this one and no real connection is made. The test decides what "the server" answers.
    /// This is the standard way to test code that calls an API, on .NET Framework and on modern .NET.
    /// </summary>
    public sealed class FakeServer : HttpMessageHandler
    {
        private readonly Func<RecordedRequest, HttpResponseMessage> _respond;

        public FakeServer(Func<RecordedRequest, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        public List<RecordedRequest> Requests { get; } = new List<RecordedRequest>();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var recorded = new RecordedRequest { Method = request.Method, Uri = request.RequestUri };
            foreach (var header in request.Headers) recorded.Headers[header.Key] = string.Join(",", header.Value);
            if (request.Content != null)
            {
                recorded.Body = await request.Content.ReadAsStringAsync().ConfigureAwait(false);
                foreach (var header in request.Content.Headers) recorded.Headers[header.Key] = string.Join(",", header.Value);
            }

            Requests.Add(recorded);
            var response = _respond(recorded);
            response.RequestMessage = request;
            return response;
        }

        public HttpClient CreateClient(string baseAddress = "https://api.example.test/")
        {
            return new HttpClient(this) { BaseAddress = new Uri(baseAddress) };
        }

        public static HttpResponseMessage Json(HttpStatusCode status, string json)
        {
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }

        public static HttpResponseMessage Status(HttpStatusCode status)
        {
            // An empty body rather than none: on .NET Framework response.Content would be null.
            return new HttpResponseMessage(status) { Content = new StringContent("") };
        }
    }
}
