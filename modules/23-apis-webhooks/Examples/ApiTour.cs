using System;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using M23.ApisWebhooks.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

// Run with:  make examples M=23     (Windows: .\course examples 23)
// Nothing here touches the network. FakeServer (Support/Http.cs) answers instead of a real server.

namespace M23.ApisWebhooks.Examples
{
    public class ApiTour
    {
        private readonly ITestOutputHelper _output;

        public ApiTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public async Task A_request_is_a_method_a_url_headers_and_maybe_a_body()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.OK, "{\"status\":\"running\"}"));
            var http = server.CreateClient();                      // BaseAddress = https://api.example.test/

            using (var request = new HttpRequestMessage(HttpMethod.Get, "machines/press-4"))
            {
                request.Headers.Add("X-Api-Key", "demo-key");
                using (var response = await http.SendAsync(request))
                {
                    _output.WriteLine((int)response.StatusCode + " " + response.StatusCode);
                    _output.WriteLine(await response.Content.ReadAsStringAsync());
                }
            }

            // What the server saw. A relative url is glued onto the BaseAddress:
            var seen = server.Requests[0];
            _output.WriteLine(seen.Method + " " + seen.Uri);
            Assert.Equal("https://api.example.test/machines/press-4", seen.Uri.ToString());
        }

        [Fact]
        public async Task HttpClient_does_not_throw_for_404_or_500_you_must_look_at_the_status()
        {
            var server = new FakeServer(_ => FakeServer.Status(HttpStatusCode.InternalServerError));
            var http = server.CreateClient();

            var response = await http.GetAsync("orders/1");        // no exception: the server DID answer

            Assert.False(response.IsSuccessStatusCode);            // true only for 200 to 299
            Assert.Equal(500, (int)response.StatusCode);

            // EnsureSuccessStatusCode turns a non-2xx answer into an exception. It is fine for
            // scripts, but it throws away the body, which usually says what was wrong.
            Assert.Throws<HttpRequestException>(() => response.EnsureSuccessStatusCode());
        }

        [Fact]
        public void Json_in_and_out_with_Json_NET()
        {
            // Json.NET (Newtonsoft.Json) is THE JSON library on .NET Framework.
            // Modern .NET has System.Text.Json built in; the ideas are the same.

            var json = JsonConvert.SerializeObject(new NewOrder("Valve", 3));
            _output.WriteLine(json);
            Assert.Equal("{\"product\":\"Valve\",\"quantity\":3}", json);

            var order = JsonConvert.DeserializeObject<Order>("{\"id\":7,\"product\":\"Valve\",\"quantity\":3,\"unknown\":true}");
            Assert.Equal(7, order.Id);                             // unknown properties are ignored

            // JObject: read JSON without writing a class for it first.
            var page = JObject.Parse("{\"items\":[1,2,3],\"nextCursor\":null}");
            Assert.Equal(3, ((JArray)page["items"]).Count);
            Assert.Null((string)page["nextCursor"]);               // JSON null becomes C# null
            Assert.Null(page["doesNotExist"]);                     // a missing property is C# null too

            Assert.ThrowsAny<JsonException>(() => JObject.Parse("this is not json"));
        }

        [Fact]
        public void Text_that_goes_into_a_url_must_be_escaped()
        {
            var cursor = "a&b=c d";

            // Without escaping, the & would start a new parameter and the server would see cursor=a.
            var url = "orders?limit=100&cursor=" + Uri.EscapeDataString(cursor);

            _output.WriteLine(url);
            Assert.Equal("orders?limit=100&cursor=a%26b%3Dc%20d", url);
        }

        [Fact]
        public void An_HMAC_is_a_fingerprint_that_only_holders_of_the_secret_can_make()
        {
            var message = Encoding.UTF8.GetBytes("batch B-17 completed");

            var mine = Hmac(message, "shared-secret");
            var again = Hmac(message, "shared-secret");
            var otherSecret = Hmac(message, "guessed-secret");
            var otherMessage = Hmac(Encoding.UTF8.GetBytes("batch B-18 completed"), "shared-secret");

            _output.WriteLine(mine);
            Assert.Equal(64, mine.Length);                         // SHA-256 = 32 bytes = 64 hex characters
            Assert.Equal(mine, again);                             // same input, same secret: same result
            Assert.NotEqual(mine, otherSecret);                    // no secret, no valid fingerprint
            Assert.NotEqual(mine, otherMessage);                   // one changed character changes everything
        }

        [Fact]
        public async Task A_timeout_arrives_as_a_TaskCanceledException()
        {
            var server = new FakeServer(_ => throw new TaskCanceledException("the request timed out"));
            var http = server.CreateClient();

            // This surprises everybody once: HttpClient's own timeout looks like a cancellation.
            // You tell the two apart by asking YOUR token whether it was cancelled.
            await Assert.ThrowsAsync<TaskCanceledException>(() => http.GetAsync("orders/1"));
        }

        private static string Hmac(byte[] message, string secret)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                return BitConverter.ToString(hmac.ComputeHash(message)).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
