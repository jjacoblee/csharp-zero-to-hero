using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using M23.ApisWebhooks.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace M23.ApisWebhooks.Solutions
{
    /// <summary>
    /// A typed client: the one class that knows the URLs, headers and JSON of the orders API.
    /// The rest of the application calls its methods and never sees HTTP.
    /// The HttpClient is handed in with its BaseAddress already set (for example
    /// https://api.example.test/), so the paths here are relative: "orders/7".
    /// </summary>
    public sealed class OrdersApiClient
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;

        public OrdersApiClient(HttpClient http, string apiKey)
        {
            _http = http;
            _apiKey = apiKey;
        }

        // EXERCISE 1a: Every request to this API needs the same two headers:
        //     X-Api-Key: <the api key>        who is calling
        //     Accept: application/json        which format the answer should have
        //   Build an HttpRequestMessage for the given method and relative url that has them.
        private HttpRequestMessage CreateRequest(HttpMethod method, string relativeUrl)
        {
            var request = new HttpRequestMessage(method, relativeUrl);
            request.Headers.Add("X-Api-Key", _apiKey);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return request;
        }

        // EXERCISE 1b: GET orders/{id}.
        //     200 -> the order, read from the JSON body
        //     404 -> null (not an error: "there is no such order" is a normal answer)
        //     anything else -> throw ApiException with the status code and the body text
        public async Task<Order> GetOrderAsync(int id, CancellationToken ct = default(CancellationToken))
        {
            using (var request = CreateRequest(HttpMethod.Get, "orders/" + id))
            using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound) return null;

                var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (response.StatusCode != HttpStatusCode.OK) throw new ApiException(response.StatusCode, body);

                return JsonConvert.DeserializeObject<Order>(body);
            }
        }

        // EXERCISE 2: POST orders, with the new order as a JSON body (Content-Type application/json)
        //   and the header  Idempotency-Key: <idempotencyKey>  so that the server can recognise a
        //   repeated attempt of the same order and not create it twice.
        //     201 -> the created order, read from the JSON body
        //     400 or 422 -> throw ApiValidationException. The body looks like
        //                   { "title": "...", "errors": { "quantity": ["must be greater than 0"] } }
        //                   Put the "errors" object into the exception (empty if there is none).
        //     anything else -> throw ApiException
        public async Task<Order> CreateOrderAsync(NewOrder order, string idempotencyKey, CancellationToken ct = default(CancellationToken))
        {
            using (var request = CreateRequest(HttpMethod.Post, "orders"))
            {
                request.Headers.Add("Idempotency-Key", idempotencyKey);
                request.Content = new StringContent(JsonConvert.SerializeObject(order), Encoding.UTF8, "application/json");

                using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
                {
                    var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                    if (response.StatusCode == HttpStatusCode.Created)
                    {
                        return JsonConvert.DeserializeObject<Order>(body);
                    }

                    if (response.StatusCode == HttpStatusCode.BadRequest || (int)response.StatusCode == 422)
                    {
                        var errors = JObject.Parse(body)["errors"]?.ToObject<Dictionary<string, string[]>>()
                                     ?? new Dictionary<string, string[]>();
                        throw new ApiValidationException(response.StatusCode, body, errors);
                    }

                    throw new ApiException(response.StatusCode, body);
                }
            }
        }

        // EXERCISE 3: The API never returns all orders at once. GET orders?limit=100 answers
        //     { "items": [ ...orders... ], "nextCursor": "abc" }
        //   While nextCursor is not null, ask for the next page with
        //     GET orders?limit=100&cursor=<nextCursor, URL-escaped>
        //   and return all orders of all pages in the order they arrived.
        //   Any status other than 200 -> ApiException.
        public async Task<List<Order>> GetAllOrdersAsync(CancellationToken ct = default(CancellationToken))
        {
            var all = new List<Order>();
            string cursor = null;

            do
            {
                var url = "orders?limit=100";
                if (cursor != null) url += "&cursor=" + Uri.EscapeDataString(cursor);

                using (var request = CreateRequest(HttpMethod.Get, url))
                using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
                {
                    var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (response.StatusCode != HttpStatusCode.OK) throw new ApiException(response.StatusCode, body);

                    var page = JObject.Parse(body);
                    all.AddRange(page["items"].ToObject<List<Order>>());
                    cursor = (string)page["nextCursor"];
                }
            }
            while (cursor != null);

            return all;
        }
    }
}
