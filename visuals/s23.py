from lib import *


class S23E1a(Sol):
    title = "23 · Solution 1 · CreateRequest"
    goal = 'Traced with CreateRequest(HttpMethod.Get, "orders/7") and the api key "secret-key"'
    module, anchor = "23", "private HttpRequestMessage CreateRequest"
    steps = [
        ("new HttpRequestMessage", "A request object that is not sent yet. The relative url will be appended to the client's BaseAddress.", "GET\nhttps://api.example.test/orders/7"),
        ("X-Api-Key", "A custom header, added by name. It tells the API which program is calling.", "X-Api-Key: secret-key"),
        ("Accept.Add", "Accept is a well-known header, so it has a typed property. It asks for the answer as JSON.", "Accept: application/json"),
        ("return request", "The caller sends it and disposes it.", ""),
    ]
    why = [
        "Every call to this API needs the same two headers. One private method means the next endpoint cannot forget them.",
        "The key is put on each request, not on `_http.DefaultRequestHeaders`. The HttpClient may be shared, and a shared client must not carry one caller's secret for everybody.",
        "On modern .NET this job usually moves into a `DelegatingHandler` registered with `AddHttpClient` (module 13). The effect is the same: the key is added in exactly one place.",
        "The api key travels in a header, never in the url. Urls are written to proxy and server logs.",
    ]


class S23E1b(Sol):
    title = "23 · Solution 1 · GetOrderAsync"
    goal = "Traced with id 7 answered by 200, then by 404, then by 500"
    module, anchor = "23", "GetOrderAsync(int id"
    steps = [
        ("using (var request", "Build the request. 'using' disposes it when the block ends, even if an exception is thrown.", "GET orders/7"),
        ("SendAsync(request, ct)", "Send and wait without blocking a thread. A response comes back for EVERY status code.", "response.StatusCode = 200"),
        ("HttpStatusCode.NotFound", "Second call: the server says there is no such order. That is a normal answer, so: null.", "404: returns null"),
        ("ReadAsStringAsync", "Read the body as text once. Both the success path and the error path need it.", '{"id":7,"product":"Valve",\n "quantity":3}'),
        ("!= HttpStatusCode.OK", "Third call: anything that is not exactly 200 becomes an exception that keeps status and body.", "500: throws ApiException"),
        ("DeserializeObject<Order>", "Only now is the text known to be an order. Turn the JSON into an object.", "Order { Id = 7,\n  Product = Valve, Quantity = 3 }"),
    ]
    why = [
        "`HttpClient` only throws when no response arrived at all. For a 404 or a 500 it returns normally, so the status check is not optional.",
        "`EnsureSuccessStatusCode()` would be shorter, but it also throws for the 404 and its exception does not contain the body, which is where the server explains itself.",
        "The check is `!= OK`, not `IsSuccessStatusCode`. A 204 is a success in general, but it carries no order, so for this call it is unexpected.",
        "`ConfigureAwait(false)` on every await: this is library code that may be called from classic ASP.NET or WinForms (module 22, exercise 4).",
        "Returning `null` for 'not found' is a convention; the method's documentation must say so. A `TryGet` shape or a result type are the alternatives.",
    ]


class S23E2(Sol):
    title = "23 · Solution 2 · CreateOrderAsync"
    goal = 'Traced with NewOrder("Valve", 3) and key "order-abc-1": first 201, then 422'
    module, anchor = "23", "CreateOrderAsync(NewOrder"
    steps = [
        ("CreateRequest(HttpMethod.Post", "Reuse the helper, so the api key and Accept header are already there.", "POST orders"),
        ("Idempotency-Key", "The key comes from the caller. A retry of the same order arrives here with the same key.", "Idempotency-Key: order-abc-1"),
        ("new StringContent", "Serialize the order to JSON text. The third argument becomes the Content-Type header.", '{"product":"Valve","quantity":3}'),
        ("SendAsync(request, ct)", "Send it.", "response.StatusCode = 201"),
        ("HttpStatusCode.Created", "201: the body is the order as the server stored it, now with an id.", "Order { Id = 12, ... }"),
        ("== 422", "Second call. 400 or 422 mean: the data is not acceptable. 422 has no enum name on Framework.", "response.StatusCode = 422"),
        ('["errors"]', "Take the 'errors' object out of the body. If it is missing, use an empty dictionary.", 'quantity:\n ["must be greater than 0"]'),
        ("throw new ApiValidationException", "A specific exception that carries the messages per field.", ""),
        ("throw new ApiException(", "Everything else: a general error with status and body.", "503: ApiException"),
    ]
    why = [
        "The idempotency key is a parameter because only the caller knows what 'the same operation' is. Created in here, every retry would get a fresh key and the server could not recognise it.",
        "`ApiValidationException` derives from `ApiException`. Callers that want to show field errors catch the specific one; everybody else catches the base type and still works.",
        "`?.` and `??` in one expression: a missing `errors` property gives `null`, and `null` becomes an empty dictionary. The caller never has to check for null.",
        "A 4xx is never retried unchanged. A 5xx or a timeout may be retried, with the same key. Module 24 builds that retry.",
        "`StringContent` sets `Content-Type: application/json; charset=utf-8`. Trying to add that header through `request.Headers` throws, because it belongs to the content.",
    ]


class S23E3(Sol):
    title = "23 · Solution 3 · GetAllOrdersAsync"
    goal = "Traced with three pages: 2 orders, 2 orders, 1 order"
    module, anchor = "23", "GetAllOrdersAsync(CancellationToken"
    steps = [
        (("var all", "string cursor"), "An empty list to collect into, and no bookmark yet.", "all = []\ncursor = null"),
        ('"orders?limit=100"', "The first request has no cursor.", "orders?limit=100"),
        ("SendAsync(request, ct)", "Ask for the page.", ""),
        ("!= HttpStatusCode.OK", "A failing page stops everything. Half a list returned as if complete would be worse.", "200: continue"),
        ("AddRange", "Parse the page and add its items to the list.", "all = [1, 2]"),
        ("page[\"nextCursor\"]", "Remember the bookmark. JSON null becomes C# null.", 'cursor = "page 2"'),
        ("while (cursor != null)", "There is a bookmark, so go round again.", ""),
        ("Uri.EscapeDataString", "This time the cursor is appended, escaped so that spaces and & cannot break the url.", "orders?limit=100\n  &cursor=page%202"),
        ("AddRange", "Second and third page are added in the order they arrive.", "all = [1, 2, 3, 4, 5]"),
        ("while (cursor != null)", "The last page has no bookmark. The loop ends.", "cursor = null"),
        ("return all", "", "5 orders, 3 requests"),
    ]
    why = [
        "`do ... while` fits because there is always a first request. The condition is checked after the page was read.",
        "Only the cursor decides whether to continue. A page with fewer items than the limit, or with none, is allowed and does not mean 'finished'.",
        "The cursor is opaque. The client stores nothing about its meaning and sends it back unchanged, apart from url-escaping.",
        "On modern .NET this would return `IAsyncEnumerable<Order>` and `yield return` each item, so a caller can stop early and memory stays flat. C# 7.3 has no async streams; a callback per page (`Func<IReadOnlyList<Order>, Task>`) is the Framework alternative.",
        "Cursor paging beats page numbers (`?page=3`): when rows are inserted while you read, page numbers shift and you see an item twice or miss one.",
    ]


class S23E4a(Sol):
    title = "23 · Solution 4 · ComputeHex and Sign"
    goal = 'Traced with the body {"id":"evt_1",...}, secret "whsec_test", timestamp 1767225600'
    module, anchor = "23", "private static string ComputeHex"
    steps = [
        ("var prefix", "The timestamp as text, followed by a dot, as bytes.", '"1767225600."  (11 bytes)'),
        ("new byte[", "One array big enough for prefix and body.", "11 + 37 = 48 bytes"),
        (("Buffer.BlockCopy(prefix", "Buffer.BlockCopy(body"), "Copy the prefix to the front and the body right behind it. The body bytes are not touched.", '1767225600.{"id":"evt_1",...}'),
        ("new HMACSHA256", "The secret, as UTF-8 bytes, is the key. 'using' wipes and frees the key material afterwards.", 'key = "whsec_test"'),
        ("ComputeHash", "The fingerprint: always 32 bytes, whatever the input size.", "94 5d ff 32 ... 76 ae"),
        ("ToString(\"x2\"", "Each byte becomes two lower-case hex characters.", '"945dff32...76ae"\n(64 characters)'),
        ("return hex.ToString()", "Sign puts it into the header format.", "t=1767225600,v1=945dff32..."),
    ]
    why = [
        "The body goes in as the bytes that travel on the wire. Any detour through a string or an object could change a byte, and one changed byte changes the whole hash.",
        "The timestamp is inside the signed data. That is what makes it trustworthy: nobody without the secret can change it and still have a matching fingerprint.",
        "`CultureInfo.InvariantCulture` for the number and the hex: output must not depend on the server's regional settings.",
        "HMAC is not the same as hashing `secret + body` yourself. That home-made construction has a known weakness (length extension). Always use the HMAC class.",
        "The value was checked against an independent tool (`openssl dgst -sha256 -hmac`). One test pins it, so sender and receiver in other languages can be compared against the same number.",
    ]


class S23E4b(Sol):
    title = "23 · Solution 4 · IsValid"
    goal = "Traced with a genuine header, then one that is 10 minutes old, then garbage"
    module, anchor = "23", "public static bool IsValid"
    steps = [
        ("header == null", "No header at all: not valid. No exception.", ""),
        ("header.Split(',')", "The header has parts separated by commas.", '["t=1767225600", "v1=945d..."]'),
        ("2);", "Split each part at the FIRST '=' only, into a name and a value.", '["t", "1767225600"]'),
        ("pair.Length != 2", "A part without '=' means the header is malformed.", '"garbage": returns false'),
        (('pair[0] == "t"', 'pair[0] == "v1"'), "Pick out the two values we need. Unknown names are ignored, which leaves room for a v2 later.", 'timestampText = "1767225600"\nreceived = "945d..."'),
        ("timestampText == null ||", "Either one missing: not valid.", ""),
        ("long.TryParse", "Digits only. 'yesterday' or '-5' are refused.", "timestamp = 1767225600"),
        ("var age", "How far is the timestamp from now, in seconds?", "genuine: 0\nold one: 600"),
        ("Math.Abs(age)", "Too old OR too far in the future: refused, even though the signature may be correct.", "600 > 300: returns false"),
        ("var expected", "Compute the fingerprint ourselves, from what we received and the secret we hold.", 'expected = "945d..."'),
        ("FixedTimeEquals(expected", "Equal, compared in constant time: the message is genuine and fresh.", "returns true"),
    ]
    why = [
        "Every malformed input returns false. This method is called with whatever the internet sends, so 'weird input' is the normal case and must never become an exception.",
        "The cheap checks come first: format, then time, and only then the hash.",
        "`Math.Abs` refuses timestamps from the future as well. Without it, an attacker who obtains one message stamped far ahead could replay it for a long time.",
        "The expected signature is computed from the timestamp in the header. If someone changed the header's timestamp to look fresh, the fingerprint no longer matches.",
        "The tolerance is a parameter and `now` is passed in. The method has no hidden clock, so tests can check 'exactly 299 seconds old' without waiting.",
    ]


class S23E4c(Sol):
    title = "23 · Solution 4 · FixedTimeEquals"
    goal = 'Traced with expected "945d" and received "945a", shortened to four characters'
    module, anchor = "23", "private static bool FixedTimeEquals"
    steps = [
        ("expected.Length != received.Length", "Different lengths can be answered at once. The length of a SHA-256 hex string is public knowledge.", "4 == 4: continue"),
        ("var difference = 0", "One number that collects every difference found.", "difference = 0"),
        ("for (var i", "Visit EVERY position. There is no early exit in this loop.", "i = 0, 1, 2, 3"),
        ("difference |=", "XOR is 0 for equal characters and not 0 otherwise. OR keeps any bit that was ever set.", "'9'^'9' = 0\n'd'^'a' = 5\ndifference = 5"),
        ("return difference == 0", "Only after the whole loop: was there any difference at all?", "5 != 0: returns false"),
    ]
    why = [
        "`==` on strings returns at the first character that differs. The time it takes therefore reveals how many leading characters of a guess were right, and with enough attempts a signature can be found one character at a time.",
        "Here the work is the same for every input of the right length, so the duration tells an attacker nothing.",
        "Modern .NET has `CryptographicOperations.FixedTimeEquals(bytes, bytes)`. Use it there. It does not exist on .NET Framework, which is why you see this loop in Framework code bases.",
        "Never 'optimise' this loop with a `break`. It would be faster and wrong.",
    ]


class S23E5(Sol):
    title = "23 · Solution 5 · WebhookReceiver.Handle"
    goal = "Traced with a genuine new event, then the same event again"
    module, anchor = "23", "public int Handle(WebhookRequest"
    steps = [
        ("TryGetValue(\"X-Signature\"", "Gate 1a: is there a signature header at all? Header names ignore case.", 'signature = "t=...,v1=..."'),
        ("WebhookSignature.IsValid", "Gate 1b: is it genuine and fresh? _clock() is 'now'; tests pass a fixed time.", "valid: continue\nforged: returns 401"),
        ("Encoding.UTF8.GetString", "Only after the signature check is the body turned into text.", '{"id":"evt_1",\n "type":"order.created"}'),
        ("JObject.Parse", "Gate 2: must be a JSON object. Text that is not JSON, or an array, throws.", ""),
        (('id = body["id"]', 'type = body["type"]'), "Read id and type, but only if each exists and is text. Otherwise null.", 'id = "evt_1"\ntype = "order.created"'),
        ("catch (JsonException)", "Not JSON: the sender's mistake, so 400.", '"not json": returns 400'),
        ("string.IsNullOrEmpty(id)", "Missing, empty or not text: also 400.", ""),
        ("_log.TryAdd(id)", "Gate 3: record the id. True means it is new.", "first time: true"),
        ("_queue.Enqueue", "Gate 4: hand the event to a worker.", 'queue: [evt_1]'),
        ("return 202", "Accepted. The sender has its answer within milliseconds.", "202"),
        ("_log.TryAdd(id)", "Second delivery of the same event: the id is known.", "second time: false"),
        ("return 200", "Success, and nothing is queued again.", "200, queue: [evt_1]"),
    ]
    why = [
        "The order of the checks is the design. Signature first, because until then the body is a stranger's text. Duplicate check last before the work, so a forged request can never use up a real event's id.",
        "A duplicate gets 200, not an error. The sender repeats until it sees a success; an error would make it send the duplicate again and again.",
        "Only `JsonException` is caught. If the log or the queue fails, the exception leaves the method, the framework answers 500, and the sender tries again later. That is exactly what should happen.",
        "`TryAdd` then `Enqueue` are two steps. If the process dies between them, the id is recorded but the event was never queued, and it is lost. In production both go into one database transaction: a unique key on the event id in the same table that is the queue. Module 25 builds that inbox.",
        "The method knows nothing about ASP.NET. That makes it testable without a web server and identical on ASP.NET Core and Web API 2.",
    ]


class S23E6a(Sol):
    title = "23 · Solution 6 · DeliverAsync, part 1: build the request"
    goal = "Traced with event evt_9 (batch.completed) for a subscriber, attempt 1"
    module, anchor = "23", "DeliverAsync(Subscription"
    rows = (0, 10)
    steps = [
        ("var body", "Turn the JSON text into bytes ONCE. These exact bytes are signed and sent.", "63 bytes of UTF-8"),
        ("new HttpRequestMessage", "A POST to the address the subscriber registered.", "POST https://customer.example.test\n     /hooks/mes"),
        ("new ByteArrayContent", "The body is the byte array itself, not a string that would be encoded again.", ""),
        ("MediaTypeHeaderValue", "Say what the bytes are.", "Content-Type:\n application/json; charset=utf-8"),
        ("X-Event-Id", "The event's id. It is the same on every attempt, so the receiver can spot a duplicate.", "X-Event-Id: evt_9"),
        ("X-Event-Type", "The type as a header lets a receiver route without parsing the body.", "X-Event-Type: batch.completed"),
        ("WebhookSignature.Sign", "Signed with THIS subscriber's secret and the current time.", "X-Signature:\n t=1767225600,v1=..."),
    ]
    why = [
        "Signing `body` and sending `body` is the whole point of the first line. Sign a string and send `StringContent`, and a later change to the encoding silently breaks every signature.",
        "Each subscriber has its own secret. If one leaks, the others are not affected, and one subscriber cannot forge events for another.",
        "The timestamp is taken fresh for every attempt. A retry two hours later must not carry a two-hour-old timestamp, or the receiver refuses it as a replay.",
        "The clock is injected (`Func<DateTimeOffset>`), so a test can fix the time and verify the signature exactly.",
    ]


class S23E6b(Sol):
    title = "23 · Solution 6 · DeliverAsync, part 2: what happened?"
    goal = "Traced with a 200, a 410, a 500 on attempt 2, and a timeout on attempt 5"
    module, anchor = "23", "DeliverAsync(Subscription"
    rows = (12, 34)
    steps = [
        ("SendAsync(request, ct)", "One attempt.", ""),
        ("IsSuccessStatusCode", "Any status from 200 to 299: they have it.", "200: Delivered"),
        ("HttpStatusCode.Gone", "410: the subscriber closed this address on purpose.", "410"),
        (("subscription.Active = false", "DeliveryOutcome.Gone"), "Switch the subscription off, so no later event is sent there. No retry.", "Active = false\nGone"),
        ("catch (HttpRequestException)", "No connection, DNS failure, connection dropped. Nothing to do here: fall through.", ""),
        ("when (!ct.IsCancellationRequested)", "A timeout arrives as TaskCanceledException. The filter catches it ONLY if the caller did not ask to stop.", "timeout: caught\nshutdown: passes through"),
        ("attempt > RetryDelays.Length", "All failures arrive here. Four delays exist, so after attempt 5 there is nothing left.", "attempt 5: GaveUp"),
        ("RetryDelays[attempt - 1]", "Otherwise: try again after the delay that belongs to this attempt.", "attempt 2: Retry in 5 min"),
    ]
    why = [
        "Three kinds of failure (error status, network error, timeout) leave the `try` the same way and share the last two lines. One place decides about retries.",
        "The method makes one attempt and returns a decision. It does not sleep and loop. A delay of two hours has to survive a restart, so the 'next attempt at' time belongs in a database row that a background worker polls (modules 14 and 26).",
        "The exception filter `when (...)` is evaluated before the stack unwinds. A cancellation requested by your own service is not caught at all and reaches the caller untouched.",
        "The delays grow: 1 minute, 5, 30, 120. A subscriber that is briefly down gets the event quickly; one that is down for long is not flooded. Module 24 adds jitter, so that many deliveries do not retry at the same second.",
        "Every non-2xx status is retried here, including 4xx. For webhooks that is the usual choice: a subscriber's misconfigured proxy answering 403 for ten minutes should not lose events.",
    ]
