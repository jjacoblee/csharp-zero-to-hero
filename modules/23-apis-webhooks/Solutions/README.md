# Solutions explained · 23 · APIs and webhooks

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### CreateRequest

*Traced with CreateRequest(HttpMethod.Get, "orders/7") and the api key "secret-key"*

![Line-by-line walkthrough of CreateRequest](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
private HttpRequestMessage CreateRequest(HttpMethod method, string relativeUrl)
{
    var request = new HttpRequestMessage(method, relativeUrl);
    request.Headers.Add("X-Api-Key", _apiKey);
    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    return request;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A request object that is not sent yet. The relative url will be appended to the client's BaseAddress. | `GET`<br>`https://api.example.test/orders/7` |
| 4 | A custom header, added by name. It tells the API which program is calling. | `X-Api-Key: secret-key` |
| 5 | Accept is a well-known header, so it has a typed property. It asks for the answer as JSON. | `Accept: application/json` |
| 6 | The caller sends it and disposes it. |  |

**Why it is written this way**

- Every call to this API needs the same two headers. One private method means the next endpoint cannot forget them.
- The key is put on each request, not on `_http.DefaultRequestHeaders`. The HttpClient may be shared, and a shared client must not carry one caller's secret for everybody.
- On modern .NET this job usually moves into a `DelegatingHandler` registered with `AddHttpClient` (module 13). The effect is the same: the key is added in exactly one place.
- The api key travels in a header, never in the url. Urls are written to proxy and server logs.

### GetOrderAsync

*Traced with id 7 answered by 200, then by 404, then by 500*

![Line-by-line walkthrough of GetOrderAsync](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public async Task<Order> GetOrderAsync(int id, CancellationToken ct = default(CancellationToken))
{
    using (var request = CreateRequest(HttpMethod.Get, "orders/" + id))
    using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
    {
        if (response.StatusCode == HttpStatusCode.NotFound) return null;

        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK) throw new ApiException(response.StatusCode,
            body);

        return JsonConvert.DeserializeObject<Order>(body);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Build the request. 'using' disposes it when the block ends, even if an exception is thrown. | `GET orders/7` |
| 4 | Send and wait without blocking a thread. A response comes back for EVERY status code. | `response.StatusCode = 200` |
| 6 | Second call: the server says there is no such order. That is a normal answer, so: null. | `404: returns null` |
| 8 | Read the body as text once. Both the success path and the error path need it. | `{"id":7,"product":"Valve",`<br>` "quantity":3}` |
| 9 | Third call: anything that is not exactly 200 becomes an exception that keeps status and body. | `500: throws ApiException` |
| 12 | Only now is the text known to be an order. Turn the JSON into an object. | `Order { Id = 7,`<br>`  Product = Valve, Quantity = 3 }` |

**Why it is written this way**

- `HttpClient` only throws when no response arrived at all. For a 404 or a 500 it returns normally, so the status check is not optional.
- `EnsureSuccessStatusCode()` would be shorter, but it also throws for the 404 and its exception does not contain the body, which is where the server explains itself.
- The check is `!= OK`, not `IsSuccessStatusCode`. A 204 is a success in general, but it carries no order, so for this call it is unexpected.
- `ConfigureAwait(false)` on every await: this is library code that may be called from classic ASP.NET or WinForms (module 22, exercise 4).
- Returning `null` for 'not found' is a convention; the method's documentation must say so. A `TryGet` shape or a result type are the alternatives.

## Exercise 2

### CreateOrderAsync

*Traced with NewOrder("Valve", 3) and key "order-abc-1": first 201, then 422*

![Line-by-line walkthrough of CreateOrderAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public async Task<Order> CreateOrderAsync(NewOrder order, string idempotencyKey,
    CancellationToken ct = default(CancellationToken))
{
    using (var request = CreateRequest(HttpMethod.Post, "orders"))
    {
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        request.Content = new StringContent(JsonConvert.SerializeObject(order), Encoding.UTF8,
            "application/json");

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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Reuse the helper, so the api key and Accept header are already there. | `POST orders` |
| 6 | The key comes from the caller. A retry of the same order arrives here with the same key. | `Idempotency-Key: order-abc-1` |
| 7 | Serialize the order to JSON text. The third argument becomes the Content-Type header. | `{"product":"Valve","quantity":3}` |
| 10 | Send it. | `response.StatusCode = 201` |
| 14 | 201: the body is the order as the server stored it, now with an id. | `Order { Id = 12, ... }` |
| 19 | Second call. 400 or 422 mean: the data is not acceptable. 422 has no enum name on Framework. | `response.StatusCode = 422` |
| 21 | Take the 'errors' object out of the body. If it is missing, use an empty dictionary. | `quantity:`<br>` ["must be greater than 0"]` |
| 23 | A specific exception that carries the messages per field. |  |
| 26 | Everything else: a general error with status and body. | `503: ApiException` |

**Why it is written this way**

- The idempotency key is a parameter because only the caller knows what 'the same operation' is. Created in here, every retry would get a fresh key and the server could not recognise it.
- `ApiValidationException` derives from `ApiException`. Callers that want to show field errors catch the specific one; everybody else catches the base type and still works.
- `?.` and `??` in one expression: a missing `errors` property gives `null`, and `null` becomes an empty dictionary. The caller never has to check for null.
- A 4xx is never retried unchanged. A 5xx or a timeout may be retried, with the same key. Module 24 builds that retry.
- `StringContent` sets `Content-Type: application/json; charset=utf-8`. Trying to add that header through `request.Headers` throws, because it belongs to the content.

## Exercise 3

### GetAllOrdersAsync

*Traced with three pages: 2 orders, 2 orders, 1 order*

![Line-by-line walkthrough of GetAllOrdersAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | An empty list to collect into, and no bookmark yet. | `all = []`<br>`cursor = null` |
| 8 | The first request has no cursor. | `orders?limit=100` |
| 12 | Ask for the page. |  |
| 15 | A failing page stops everything. Half a list returned as if complete would be worse. | `200: continue` |
| 18 | Parse the page and add its items to the list. | `all = [1, 2]` |
| 19 | Remember the bookmark. JSON null becomes C# null. | `cursor = "page 2"` |
| 22 | There is a bookmark, so go round again. |  |
| 9 | This time the cursor is appended, escaped so that spaces and & cannot break the url. | `orders?limit=100`<br>`  &cursor=page%202` |
| 18 | Second and third page are added in the order they arrive. | `all = [1, 2, 3, 4, 5]` |
| 22 | The last page has no bookmark. The loop ends. | `cursor = null` |
| 24 |  | `5 orders, 3 requests` |

**Why it is written this way**

- `do ... while` fits because there is always a first request. The condition is checked after the page was read.
- Only the cursor decides whether to continue. A page with fewer items than the limit, or with none, is allowed and does not mean 'finished'.
- The cursor is opaque. The client stores nothing about its meaning and sends it back unchanged, apart from url-escaping.
- On modern .NET this would return `IAsyncEnumerable<Order>` and `yield return` each item, so a caller can stop early and memory stays flat. C# 7.3 has no async streams; a callback per page (`Func<IReadOnlyList<Order>, Task>`) is the Framework alternative.
- Cursor paging beats page numbers (`?page=3`): when rows are inserted while you read, page numbers shift and you see an item twice or miss one.

## Exercise 4

### ComputeHex and Sign

*Traced with the body {"id":"evt_1",...}, secret "whsec_test", timestamp 1767225600*

![Line-by-line walkthrough of ComputeHex and Sign](../media/sol4a.gif)

<sub>[Open as a video](../media/sol4a.mp4) to pause on any step.</sub>

```csharp
private static string ComputeHex(byte[] body, string secret, long timestamp)
{
    var prefix = Encoding.UTF8.GetBytes(timestamp.ToString(CultureInfo.InvariantCulture) + ".");
    var signed = new byte[prefix.Length + body.Length];
    Buffer.BlockCopy(prefix, 0, signed, 0, prefix.Length);
    Buffer.BlockCopy(body, 0, signed, prefix.Length, body.Length);

    using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
    {
        var hash = hmac.ComputeHash(signed);
        var hex = new StringBuilder(hash.Length * 2);
        foreach (var b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return hex.ToString();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The timestamp as text, followed by a dot, as bytes. | `"1767225600."  (11 bytes)` |
| 4 | One array big enough for prefix and body. | `11 + 37 = 48 bytes` |
| 5–6 | Copy the prefix to the front and the body right behind it. The body bytes are not touched. | `1767225600.{"id":"evt_1",...}` |
| 8 | The secret, as UTF-8 bytes, is the key. 'using' wipes and frees the key material afterwards. | `key = "whsec_test"` |
| 10 | The fingerprint: always 32 bytes, whatever the input size. | `94 5d ff 32 ... 76 ae` |
| 12 | Each byte becomes two lower-case hex characters. | `"945dff32...76ae"`<br>`(64 characters)` |
| 13 | Sign puts it into the header format. | `t=1767225600,v1=945dff32...` |

**Why it is written this way**

- The body goes in as the bytes that travel on the wire. Any detour through a string or an object could change a byte, and one changed byte changes the whole hash.
- The timestamp is inside the signed data. That is what makes it trustworthy: nobody without the secret can change it and still have a matching fingerprint.
- `CultureInfo.InvariantCulture` for the number and the hex: output must not depend on the server's regional settings.
- HMAC is not the same as hashing `secret + body` yourself. That home-made construction has a known weakness (length extension). Always use the HMAC class.
- The value was checked against an independent tool (`openssl dgst -sha256 -hmac`). One test pins it, so sender and receiver in other languages can be compared against the same number.

### IsValid

*Traced with a genuine header, then one that is 10 minutes old, then garbage*

![Line-by-line walkthrough of IsValid](../media/sol4b.gif)

<sub>[Open as a video](../media/sol4b.mp4) to pause on any step.</sub>

```csharp
public static bool IsValid(byte[] body, string header, string secret, DateTimeOffset now,
    TimeSpan tolerance)
{
    if (header == null) return false;

    string timestampText = null;
    string received = null;
    foreach (var part in header.Split(','))
    {
        var pair = part.Split(new[] { '=' }, 2);
        if (pair.Length != 2) return false;
        if (pair[0] == "t") timestampText = pair[1];
        if (pair[0] == "v1") received = pair[1];
    }

    if (timestampText == null || received == null) return false;
    if (!long.TryParse(timestampText, NumberStyles.None, CultureInfo.InvariantCulture,
        out var timestamp)) return false;

    var age = now.ToUnixTimeSeconds() - timestamp;
    if (Math.Abs(age) > tolerance.TotalSeconds) return false;

    var expected = ComputeHex(body, secret, timestamp);
    return FixedTimeEquals(expected, received);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | No header at all: not valid. No exception. |  |
| 8 | The header has parts separated by commas. | `["t=1767225600", "v1=945d..."]` |
| 10 | Split each part at the FIRST '=' only, into a name and a value. | `["t", "1767225600"]` |
| 11 | A part without '=' means the header is malformed. | `"garbage": returns false` |
| 12–13 | Pick out the two values we need. Unknown names are ignored, which leaves room for a v2 later. | `timestampText = "1767225600"`<br>`received = "945d..."` |
| 16 | Either one missing: not valid. |  |
| 17 | Digits only. 'yesterday' or '-5' are refused. | `timestamp = 1767225600` |
| 20 | How far is the timestamp from now, in seconds? | `genuine: 0`<br>`old one: 600` |
| 21 | Too old OR too far in the future: refused, even though the signature may be correct. | `600 > 300: returns false` |
| 23 | Compute the fingerprint ourselves, from what we received and the secret we hold. | `expected = "945d..."` |
| 24 | Equal, compared in constant time: the message is genuine and fresh. | `returns true` |

**Why it is written this way**

- Every malformed input returns false. This method is called with whatever the internet sends, so 'weird input' is the normal case and must never become an exception.
- The cheap checks come first: format, then time, and only then the hash.
- `Math.Abs` refuses timestamps from the future as well. Without it, an attacker who obtains one message stamped far ahead could replay it for a long time.
- The expected signature is computed from the timestamp in the header. If someone changed the header's timestamp to look fresh, the fingerprint no longer matches.
- The tolerance is a parameter and `now` is passed in. The method has no hidden clock, so tests can check 'exactly 299 seconds old' without waiting.

### FixedTimeEquals

*Traced with expected "945d" and received "945a", shortened to four characters*

![Line-by-line walkthrough of FixedTimeEquals](../media/sol4c.gif)

<sub>[Open as a video](../media/sol4c.mp4) to pause on any step.</sub>

```csharp
private static bool FixedTimeEquals(string expected, string received)
{
    if (expected.Length != received.Length) return false;

    var difference = 0;
    for (var i = 0; i < expected.Length; i++)
    {
        difference |= expected[i] ^ received[i];
    }

    return difference == 0;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Different lengths can be answered at once. The length of a SHA-256 hex string is public knowledge. | `4 == 4: continue` |
| 5 | One number that collects every difference found. | `difference = 0` |
| 6 | Visit EVERY position. There is no early exit in this loop. | `i = 0, 1, 2, 3` |
| 8 | XOR is 0 for equal characters and not 0 otherwise. OR keeps any bit that was ever set. | `'9'^'9' = 0`<br>`'d'^'a' = 5`<br>`difference = 5` |
| 11 | Only after the whole loop: was there any difference at all? | `5 != 0: returns false` |

**Why it is written this way**

- `==` on strings returns at the first character that differs. The time it takes therefore reveals how many leading characters of a guess were right, and with enough attempts a signature can be found one character at a time.
- Here the work is the same for every input of the right length, so the duration tells an attacker nothing.
- Modern .NET has `CryptographicOperations.FixedTimeEquals(bytes, bytes)`. Use it there. It does not exist on .NET Framework, which is why you see this loop in Framework code bases.
- Never 'optimise' this loop with a `break`. It would be faster and wrong.

## Exercise 5

### WebhookReceiver.Handle

*Traced with a genuine new event, then the same event again*

![Line-by-line walkthrough of WebhookReceiver.Handle](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public int Handle(WebhookRequest request)
{
    if (!request.Headers.TryGetValue("X-Signature", out var signature)) return 401;
    if (!WebhookSignature.IsValid(request.Body, signature, _secret, _clock(),
        Tolerance)) return 401;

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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Gate 1a: is there a signature header at all? Header names ignore case. | `signature = "t=...,v1=..."` |
| 4 | Gate 1b: is it genuine and fresh? _clock() is 'now'; tests pass a fixed time. | `valid: continue`<br>`forged: returns 401` |
| 7 | Only after the signature check is the body turned into text. | `{"id":"evt_1",`<br>` "type":"order.created"}` |
| 12 | Gate 2: must be a JSON object. Text that is not JSON, or an array, throws. |  |
| 13–14 | Read id and type, but only if each exists and is text. Otherwise null. | `id = "evt_1"`<br>`type = "order.created"` |
| 16 | Not JSON: the sender's mistake, so 400. | `"not json": returns 400` |
| 21 | Missing, empty or not text: also 400. |  |
| 23 | Gate 3: record the id. True means it is new. | `first time: true` |
| 25 | Gate 4: hand the event to a worker. | `queue: [evt_1]` |
| 26 | Accepted. The sender has its answer within milliseconds. | `202` |
| 23 | Second delivery of the same event: the id is known. | `second time: false` |
| 23 | Success, and nothing is queued again. | `200, queue: [evt_1]` |

**Why it is written this way**

- The order of the checks is the design. Signature first, because until then the body is a stranger's text. Duplicate check last before the work, so a forged request can never use up a real event's id.
- A duplicate gets 200, not an error. The sender repeats until it sees a success; an error would make it send the duplicate again and again.
- Only `JsonException` is caught. If the log or the queue fails, the exception leaves the method, the framework answers 500, and the sender tries again later. That is exactly what should happen.
- `TryAdd` then `Enqueue` are two steps. If the process dies between them, the id is recorded but the event was never queued, and it is lost. In production both go into one database transaction: a unique key on the event id in the same table that is the queue. Module 25 builds that inbox.
- The method knows nothing about ASP.NET. That makes it testable without a web server and identical on ASP.NET Core and Web API 2.

## Exercise 6

### DeliverAsync, part 1: build the request

*Traced with event evt_9 (batch.completed) for a subscriber, attempt 1*

![Line-by-line walkthrough of DeliverAsync, part 1: build the request](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public async Task<DeliveryResult> DeliverAsync(Subscription subscription, string eventId,
    string eventType, string json, int attempt, CancellationToken ct = default(CancellationToken))
{
    var body = Encoding.UTF8.GetBytes(json);

    using (var request = new HttpRequestMessage(HttpMethod.Post, subscription.Url))
    {
        request.Content = new ByteArrayContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        request.Headers.Add("X-Event-Id", eventId);
        request.Headers.Add("X-Event-Type", eventType);
        request.Headers.Add("X-Signature", WebhookSignature.Sign(body, subscription.Secret,
            _clock().ToUnixTimeSeconds()));
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Turn the JSON text into bytes ONCE. These exact bytes are signed and sent. | `63 bytes of UTF-8` |
| 6 | A POST to the address the subscriber registered. | `POST https://customer.example.test`<br>`     /hooks/mes` |
| 8 | The body is the byte array itself, not a string that would be encoded again. |  |
| 9 | Say what the bytes are. | `Content-Type:`<br>` application/json; charset=utf-8` |
| 10 | The event's id. It is the same on every attempt, so the receiver can spot a duplicate. | `X-Event-Id: evt_9` |
| 11 | The type as a header lets a receiver route without parsing the body. | `X-Event-Type: batch.completed` |
| 12 | Signed with THIS subscriber's secret and the current time. | `X-Signature:`<br>` t=1767225600,v1=...` |

**Why it is written this way**

- Signing `body` and sending `body` is the whole point of the first line. Sign a string and send `StringContent`, and a later change to the encoding silently breaks every signature.
- Each subscriber has its own secret. If one leaks, the others are not affected, and one subscriber cannot forge events for another.
- The timestamp is taken fresh for every attempt. A retry two hours later must not carry a two-hour-old timestamp, or the receiver refuses it as a replay.
- The clock is injected (`Func<DateTimeOffset>`), so a test can fix the time and verify the signature exactly.

### DeliverAsync, part 2: what happened?

*Traced with a 200, a 410, a 500 on attempt 2, and a timeout on attempt 5*

![Line-by-line walkthrough of DeliverAsync, part 2: what happened?](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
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
    }
    catch (TaskCanceledException) when (!ct.IsCancellationRequested)
    {
    }
}

if (attempt > RetryDelays.Length) return new DeliveryResult(DeliveryOutcome.GaveUp);
return new DeliveryResult(DeliveryOutcome.Retry, RetryDelays[attempt - 1]);
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One attempt. |  |
| 5 | Any status from 200 to 299: they have it. | `200: Delivered` |
| 7 | 410: the subscriber closed this address on purpose. | `410` |
| 9–10 | Switch the subscription off, so no later event is sent there. No retry. | `Active = false`<br>`Gone` |
| 14 | No connection, DNS failure, connection dropped. Nothing to do here: fall through. |  |
| 17 | A timeout arrives as TaskCanceledException. The filter catches it ONLY if the caller did not ask to stop. | `timeout: caught`<br>`shutdown: passes through` |
| 22 | All failures arrive here. Four delays exist, so after attempt 5 there is nothing left. | `attempt 5: GaveUp` |
| 23 | Otherwise: try again after the delay that belongs to this attempt. | `attempt 2: Retry in 5 min` |

**Why it is written this way**

- Three kinds of failure (error status, network error, timeout) leave the `try` the same way and share the last two lines. One place decides about retries.
- The method makes one attempt and returns a decision. It does not sleep and loop. A delay of two hours has to survive a restart, so the 'next attempt at' time belongs in a database row that a background worker polls (modules 14 and 26).
- The exception filter `when (...)` is evaluated before the stack unwinds. A cancellation requested by your own service is not caught at all and reaches the caller untouched.
- The delays grow: 1 minute, 5, 30, 120. A subscriber that is briefly down gets the event quickly; one that is down for long is not flooded. Module 24 adds jitter, so that many deliveries do not retry at the same second.
- Every non-2xx status is retried here, including 4xx. For webhooks that is the usual choice: a subscriber's misconfigured proxy answering 403 for ten minutes should not lose events.
