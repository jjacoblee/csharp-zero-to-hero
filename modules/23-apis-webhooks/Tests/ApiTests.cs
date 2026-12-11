using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using M23.ApisWebhooks.Support;
using Newtonsoft.Json.Linq;
using Xunit;
#if USE_SOLUTIONS
using M23.ApisWebhooks.Solutions;
#else
using M23.ApisWebhooks.Exercises;
#endif

// No test here touches the network. FakeServer (Support/Http.cs) plays the other side.

namespace M23.ApisWebhooks.Tests
{
    public class Ex1_GetOrderTests
    {
        [Fact]
        public async Task Ex1_Sends_a_GET_with_the_api_key_and_asks_for_json()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.OK, "{\"id\":7,\"product\":\"Valve\",\"quantity\":3}"));
            var client = new OrdersApiClient(server.CreateClient(), "secret-key");

            await client.GetOrderAsync(7);

            var request = Assert.Single(server.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://api.example.test/orders/7", request.Uri.ToString());
            Assert.Equal("secret-key", request.Headers["X-Api-Key"]);
            Assert.Contains("application/json", request.Headers["Accept"]);
        }

        [Fact]
        public async Task Ex1_Reads_the_order_from_the_json_body()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.OK, "{\"id\":7,\"product\":\"Valve\",\"quantity\":3}"));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            var order = await client.GetOrderAsync(7);

            Assert.Equal(7, order.Id);
            Assert.Equal("Valve", order.Product);
            Assert.Equal(3, order.Quantity);
        }

        [Fact]
        public async Task Ex1_Not_found_is_null_not_an_exception()
        {
            var server = new FakeServer(_ => FakeServer.Status(HttpStatusCode.NotFound));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            Assert.Null(await client.GetOrderAsync(404));
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.NoContent)]
        public async Task Ex1_Any_other_status_is_an_ApiException_that_keeps_status_and_body(HttpStatusCode status)
        {
            var server = new FakeServer(_ => FakeServer.Json(status, "{\"detail\":\"what went wrong\"}"));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            var error = await Assert.ThrowsAsync<ApiException>(() => client.GetOrderAsync(1));

            Assert.Equal(status, error.StatusCode);
            Assert.Contains("what went wrong", error.Body);
        }
    }

    public class Ex2_CreateOrderTests
    {
        [Fact]
        public async Task Ex2_Posts_json_with_an_idempotency_key()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.Created, "{\"id\":12,\"product\":\"Valve\",\"quantity\":3}"));
            var client = new OrdersApiClient(server.CreateClient(), "secret-key");

            var created = await client.CreateOrderAsync(new NewOrder("Valve", 3), "order-abc-1");

            Assert.Equal(12, created.Id);
            var request = Assert.Single(server.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://api.example.test/orders", request.Uri.ToString());
            Assert.Equal("order-abc-1", request.Headers["Idempotency-Key"]);
            Assert.Equal("secret-key", request.Headers["X-Api-Key"]);
            Assert.StartsWith("application/json", request.Headers["Content-Type"]);
            var sent = JObject.Parse(request.Body);
            Assert.Equal("Valve", (string)sent["product"]);
            Assert.Equal(3, (int)sent["quantity"]);
        }

        [Theory]
        [InlineData(400)]
        [InlineData(422)]
        public async Task Ex2_A_validation_error_carries_the_field_messages(int status)
        {
            var server = new FakeServer(_ => FakeServer.Json((HttpStatusCode)status,
                "{\"title\":\"Validation failed\",\"errors\":{\"quantity\":[\"must be greater than 0\"],\"product\":[\"is required\",\"is too short\"]}}"));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            var error = await Assert.ThrowsAsync<ApiValidationException>(() => client.CreateOrderAsync(new NewOrder("", 0), "key-1"));

            Assert.Equal(status, (int)error.StatusCode);
            Assert.Equal(new[] { "must be greater than 0" }, error.Errors["quantity"]);
            Assert.Equal(2, error.Errors["product"].Length);
        }

        [Fact]
        public async Task Ex2_A_validation_error_without_details_has_no_field_messages()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.BadRequest, "{\"title\":\"Bad request\"}"));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            var error = await Assert.ThrowsAsync<ApiValidationException>(() => client.CreateOrderAsync(new NewOrder("Valve", 1), "key-1"));

            Assert.Empty(error.Errors);
        }

        [Fact]
        public async Task Ex2_A_server_error_is_a_plain_ApiException()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.ServiceUnavailable, "{}"));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            var error = await Assert.ThrowsAsync<ApiException>(() => client.CreateOrderAsync(new NewOrder("Valve", 1), "key-1"));

            Assert.IsNotType<ApiValidationException>(error);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, error.StatusCode);
        }
    }

    public class Ex3_PagingTests
    {
        private static string Page(int firstId, int count, string nextCursor)
        {
            var items = string.Join(",", Enumerable.Range(firstId, count).Select(i => "{\"id\":" + i + ",\"product\":\"P" + i + "\",\"quantity\":1}"));
            return "{\"items\":[" + items + "],\"nextCursor\":" + (nextCursor == null ? "null" : "\"" + nextCursor + "\"") + "}";
        }

        [Fact]
        public async Task Ex3_Follows_the_cursor_until_there_is_none()
        {
            var server = new FakeServer(request =>
            {
                var query = request.Uri.Query;
                if (query.Contains("cursor=page%202")) return FakeServer.Json(HttpStatusCode.OK, Page(3, 2, "p&3"));
                if (query.Contains("cursor=p%263")) return FakeServer.Json(HttpStatusCode.OK, Page(5, 1, null));
                return FakeServer.Json(HttpStatusCode.OK, Page(1, 2, "page 2"));
            });
            var client = new OrdersApiClient(server.CreateClient(), "secret-key");

            var orders = await client.GetAllOrdersAsync();

            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, orders.Select(o => o.Id));
            Assert.Equal(3, server.Requests.Count);
            Assert.Equal("?limit=100", server.Requests[0].Uri.Query);
            Assert.All(server.Requests, r => Assert.Contains("limit=100", r.Uri.Query));
            Assert.All(server.Requests, r => Assert.Equal("secret-key", r.Headers["X-Api-Key"]));
        }

        [Fact]
        public async Task Ex3_One_page_means_one_request()
        {
            var server = new FakeServer(_ => FakeServer.Json(HttpStatusCode.OK, Page(1, 0, null)));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            Assert.Empty(await client.GetAllOrdersAsync());
            Assert.Single(server.Requests);
        }

        [Fact]
        public async Task Ex3_A_failing_page_stops_with_an_ApiException()
        {
            var calls = 0;
            var server = new FakeServer(_ => ++calls == 1
                ? FakeServer.Json(HttpStatusCode.OK, Page(1, 2, "next"))
                : FakeServer.Json(HttpStatusCode.InternalServerError, "{}"));
            var client = new OrdersApiClient(server.CreateClient(), "k");

            await Assert.ThrowsAsync<ApiException>(() => client.GetAllOrdersAsync());
            Assert.Equal(2, server.Requests.Count);
        }
    }

    public class Ex4_SignatureTests
    {
        private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"id\":\"evt_1\",\"type\":\"order.created\"}");
        private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1767225600);
        private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

        [Fact]
        public void Ex4_Sign_matches_a_value_calculated_by_another_tool()
        {
            // HMAC-SHA256 with key "whsec_test" over the bytes of:  1767225600.{"id":"evt_1","type":"order.created"}
            Assert.Equal(
                "t=1767225600,v1=945dff327a4240c53901668be75b6f7cd278ffbaf3d53d4e3ecc9f5ee4ff76ae",
                WebhookSignature.Sign(Body, "whsec_test", 1767225600));
        }

        [Fact]
        public void Ex4_A_signature_made_by_Sign_is_valid()
        {
            var header = WebhookSignature.Sign(Body, "whsec_test", Now.ToUnixTimeSeconds());

            Assert.True(WebhookSignature.IsValid(Body, header, "whsec_test", Now, FiveMinutes));
        }

        [Fact]
        public void Ex4_A_changed_body_is_refused()
        {
            var header = WebhookSignature.Sign(Body, "whsec_test", Now.ToUnixTimeSeconds());
            var tampered = Encoding.UTF8.GetBytes("{\"id\":\"evt_1\",\"type\":\"order.deleted\"}");

            Assert.False(WebhookSignature.IsValid(tampered, header, "whsec_test", Now, FiveMinutes));
        }

        [Fact]
        public void Ex4_The_wrong_secret_is_refused()
        {
            var header = WebhookSignature.Sign(Body, "somebody-elses-secret", Now.ToUnixTimeSeconds());

            Assert.False(WebhookSignature.IsValid(Body, header, "whsec_test", Now, FiveMinutes));
        }

        [Fact]
        public void Ex4_A_changed_timestamp_is_refused_because_it_is_part_of_what_was_signed()
        {
            var old = Now.AddHours(-2).ToUnixTimeSeconds();
            var header = WebhookSignature.Sign(Body, "whsec_test", old).Replace("t=" + old, "t=" + Now.ToUnixTimeSeconds());

            Assert.False(WebhookSignature.IsValid(Body, header, "whsec_test", Now, FiveMinutes));
        }

        [Theory]
        [InlineData(-299, true)]
        [InlineData(-301, false)]
        [InlineData(299, true)]
        [InlineData(301, false)]
        public void Ex4_Old_or_future_messages_are_refused_even_with_a_correct_signature(int secondsFromNow, bool expected)
        {
            var header = WebhookSignature.Sign(Body, "whsec_test", Now.ToUnixTimeSeconds() + secondsFromNow);

            Assert.Equal(expected, WebhookSignature.IsValid(Body, header, "whsec_test", Now, FiveMinutes));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("garbage")]
        [InlineData("t=1767225600")]
        [InlineData("v1=abc")]
        [InlineData("t=yesterday,v1=abc")]
        [InlineData("t=1767225600,v1=")]
        [InlineData("t=1767225600,v1=tooshort")]
        public void Ex4_Malformed_headers_are_refused_without_an_exception(string header)
        {
            Assert.False(WebhookSignature.IsValid(Body, header, "whsec_test", Now, FiveMinutes));
        }
    }

    public class Ex5_ReceiverTests
    {
        private const string Secret = "whsec_test";
        private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1767225600);

        private readonly InMemoryEventLog _log = new InMemoryEventLog();
        private readonly InMemoryWorkQueue _queue = new InMemoryWorkQueue();

        private WebhookReceiver Receiver()
        {
            return new WebhookReceiver(Secret, _log, _queue, () => Now);
        }

        private static WebhookRequest Signed(string json, string secret = Secret, DateTimeOffset? at = null)
        {
            var body = Encoding.UTF8.GetBytes(json);
            var headers = new Dictionary<string, string>
            {
                { "x-signature", WebhookSignature.Sign(body, secret, (at ?? Now).ToUnixTimeSeconds()) },   // header names are case-insensitive
            };
            return new WebhookRequest(body, headers);
        }

        [Fact]
        public void Ex5_A_new_event_is_queued_and_accepted()
        {
            var json = "{\"id\":\"evt_1\",\"type\":\"order.created\",\"data\":{\"orderId\":7}}";

            Assert.Equal(202, Receiver().Handle(Signed(json)));

            var item = Assert.Single(_queue.Items);
            Assert.Equal(("evt_1", "order.created", json), item);
        }

        [Fact]
        public void Ex5_The_same_event_twice_is_done_once()
        {
            var receiver = Receiver();
            var json = "{\"id\":\"evt_1\",\"type\":\"order.created\"}";

            Assert.Equal(202, receiver.Handle(Signed(json)));
            Assert.Equal(200, receiver.Handle(Signed(json)));

            Assert.Single(_queue.Items);
        }

        [Fact]
        public void Ex5_No_signature_header_is_unauthorized()
        {
            var request = new WebhookRequest(Encoding.UTF8.GetBytes("{\"id\":\"evt_1\",\"type\":\"x\"}"), new Dictionary<string, string>());

            Assert.Equal(401, Receiver().Handle(request));
            Assert.Empty(_queue.Items);
        }

        [Fact]
        public void Ex5_A_wrong_signature_is_unauthorized_and_leaves_no_trace()
        {
            var receiver = Receiver();
            var json = "{\"id\":\"evt_1\",\"type\":\"order.created\"}";

            Assert.Equal(401, receiver.Handle(Signed(json, secret: "attacker")));
            Assert.Empty(_queue.Items);

            // The id must not have been remembered by the failed attempt:
            Assert.Equal(202, receiver.Handle(Signed(json)));
        }

        [Fact]
        public void Ex5_A_replayed_old_message_is_unauthorized()
        {
            var json = "{\"id\":\"evt_1\",\"type\":\"order.created\"}";

            Assert.Equal(401, Receiver().Handle(Signed(json, at: Now.AddMinutes(-10))));
        }

        [Fact]
        public void Ex5_The_signature_is_checked_before_the_body_is_parsed()
        {
            var request = Signed("this is not json", secret: "attacker");

            Assert.Equal(401, Receiver().Handle(request));
        }

        [Theory]
        [InlineData("this is not json")]
        [InlineData("[1,2,3]")]
        [InlineData("{\"type\":\"order.created\"}")]
        [InlineData("{\"id\":\"evt_1\"}")]
        [InlineData("{\"id\":17,\"type\":\"order.created\"}")]
        [InlineData("{\"id\":\"\",\"type\":\"order.created\"}")]
        public void Ex5_A_correctly_signed_but_malformed_body_is_a_bad_request(string json)
        {
            Assert.Equal(400, Receiver().Handle(Signed(json)));
            Assert.Empty(_queue.Items);
        }
    }

    public class Ex6_SenderTests
    {
        private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1767225600);
        private const string Json = "{\"id\":\"evt_9\",\"type\":\"batch.completed\",\"data\":{\"batch\":\"B-17\"}}";

        private static Subscription Sub()
        {
            return new Subscription("sub_1", "https://customer.example.test/hooks/mes", "whsec_customer");
        }

        private static WebhookSender Sender(FakeServer server)
        {
            return new WebhookSender(new HttpClient(server), () => Now);
        }

        [Fact]
        public async Task Ex6_Posts_the_event_signed_so_that_a_receiver_accepts_it()
        {
            var server = new FakeServer(_ => FakeServer.Status(HttpStatusCode.OK));

            var result = await Sender(server).DeliverAsync(Sub(), "evt_9", "batch.completed", Json, attempt: 1);

            Assert.Equal(DeliveryOutcome.Delivered, result.Outcome);
            Assert.Null(result.RetryAfter);
            var request = Assert.Single(server.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://customer.example.test/hooks/mes", request.Uri.ToString());
            Assert.Equal(Json, request.Body);
            Assert.StartsWith("application/json", request.Headers["Content-Type"]);
            Assert.Equal("evt_9", request.Headers["X-Event-Id"]);
            Assert.Equal("batch.completed", request.Headers["X-Event-Type"]);
            Assert.True(WebhookSignature.IsValid(Encoding.UTF8.GetBytes(request.Body), request.Headers["X-Signature"], "whsec_customer", Now, TimeSpan.FromMinutes(5)));
        }

        [Theory]
        [InlineData(200)]
        [InlineData(202)]
        [InlineData(204)]
        public async Task Ex6_Any_2xx_counts_as_delivered(int status)
        {
            var server = new FakeServer(_ => FakeServer.Status((HttpStatusCode)status));

            Assert.Equal(DeliveryOutcome.Delivered, (await Sender(server).DeliverAsync(Sub(), "evt_9", "t", Json, 1)).Outcome);
        }

        [Fact]
        public async Task Ex6_Gone_switches_the_subscription_off_and_is_not_retried()
        {
            var server = new FakeServer(_ => FakeServer.Status(HttpStatusCode.Gone));
            var subscription = Sub();

            var result = await Sender(server).DeliverAsync(subscription, "evt_9", "t", Json, 1);

            Assert.Equal(DeliveryOutcome.Gone, result.Outcome);
            Assert.False(subscription.Active);
            Assert.Null(result.RetryAfter);
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 5)]
        [InlineData(3, 30)]
        [InlineData(4, 120)]
        public async Task Ex6_A_failure_is_retried_later_and_later(int attempt, int expectedMinutes)
        {
            var server = new FakeServer(_ => FakeServer.Status(HttpStatusCode.InternalServerError));
            var subscription = Sub();

            var result = await Sender(server).DeliverAsync(subscription, "evt_9", "t", Json, attempt);

            Assert.Equal(DeliveryOutcome.Retry, result.Outcome);
            Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), result.RetryAfter);
            Assert.True(subscription.Active);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(6)]
        public async Task Ex6_After_the_fifth_failed_attempt_it_gives_up(int attempt)
        {
            var server = new FakeServer(_ => FakeServer.Status(HttpStatusCode.BadGateway));

            var result = await Sender(server).DeliverAsync(Sub(), "evt_9", "t", Json, attempt);

            Assert.Equal(DeliveryOutcome.GaveUp, result.Outcome);
            Assert.Null(result.RetryAfter);
        }

        [Fact]
        public async Task Ex6_A_network_error_is_a_retry_not_a_crash()
        {
            var server = new FakeServer(_ => throw new HttpRequestException("connection refused"));

            var result = await Sender(server).DeliverAsync(Sub(), "evt_9", "t", Json, 1);

            Assert.Equal(DeliveryOutcome.Retry, result.Outcome);
        }

        [Fact]
        public async Task Ex6_A_timeout_is_a_retry_not_a_crash()
        {
            // This is how HttpClient reports its own timeout.
            var server = new FakeServer(_ => throw new TaskCanceledException("the request timed out"));

            var result = await Sender(server).DeliverAsync(Sub(), "evt_9", "t", Json, 2);

            Assert.Equal(DeliveryOutcome.Retry, result.Outcome);
            Assert.Equal(TimeSpan.FromMinutes(5), result.RetryAfter);
        }

        [Fact]
        public async Task Ex6_When_the_caller_cancels_the_cancellation_comes_through()
        {
            var cts = new CancellationTokenSource();
            var server = new FakeServer(_ =>
            {
                cts.Cancel();
                throw new TaskCanceledException();
            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Sender(server).DeliverAsync(Sub(), "evt_9", "t", Json, 1, cts.Token));
        }
    }
}
