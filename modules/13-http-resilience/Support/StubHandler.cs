using System.Net;
using System.Text;

namespace M13.HttpResilience.Support;

/// <summary>
/// The seam for testing HttpClient code: replace the innermost handler (the one that would open a
/// socket) with one that answers from a script. Everything above it, your client, your handlers,
/// the retry policy, runs for real. This is `nock` / `msw` for .NET.
/// </summary>
public sealed class StubHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _script = new();
    private Func<HttpRequestMessage, HttpResponseMessage> _fallback = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

    public List<RecordedRequest> Requests { get; } = [];

    public StubHandler Then(HttpStatusCode status, string? json = null)
    {
        _script.Enqueue(_ => Response(status, json));
        return this;
    }

    public StubHandler Always(HttpStatusCode status, string? json = null)
    {
        _fallback = _ => Response(status, json);
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        lock (Requests)
        {
            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri!,
                request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase)));

            var respond = _script.Count > 0 ? _script.Dequeue() : _fallback;
            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Response(HttpStatusCode status, string? json) =>
        new(status) { Content = new StringContent(json ?? "", Encoding.UTF8, "application/json") };
}

public sealed record RecordedRequest(HttpMethod Method, Uri Uri, IReadOnlyDictionary<string, string> Headers);
