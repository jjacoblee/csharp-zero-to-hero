# 23 · APIs and webhooks

**Level:** intermediate to advanced · **Time:** 4–5 hours · **Prerequisites:** 04, 06, 22 (09 and 13 help)

> **Who this is for:** your systems have to talk to other systems. An ERP, a MES, a label printer
> service, a supplier portal, a cloud platform. Two patterns cover almost all of it: you **call an
> API**, or somebody **calls your webhook**. This module teaches both ends of both patterns, in
> code that compiles as C# 7.3 and runs on .NET Framework 4.8 and on .NET 10.

<!-- real-world:start -->
## Real-world example

**The situation.** The ERP calls your service when an order changes, and you call the ERP back to
confirm. One day someone outside starts sending "order cancelled" requests to your public endpoint.

**What goes wrong.** Everything returns `200 OK`, even failures. A retried `POST` creates the order
twice. The client reads only the first page of 500 orders and calls it done. The webhook endpoint
believes any request that has the right shape.

**The solved pattern.** **Speak HTTP properly, read to the end, and check who sent it.** Status
codes and headers mean what the standard says. Lists are read page by page until the last one. Every
webhook carries an HMAC signature made with a shared secret, checked before anything else, and the
sender tries again later when delivery fails. Stripe, GitHub and Shopify all sign their webhooks
this way. Exercises 1 to 3 call an API, 4 signs and checks, 5 receives a webhook, and 6 sends one.

**Interview version:** "What is the difference between `PUT` and `PATCH`?"
**Job version:** act only on messages the ERP really sent, and read all 500 orders, not the first
50.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

An **API** (application programming interface) is a set of addresses on a server that programs
can call. "Give me order 7." "Create this order." Almost every API you will meet speaks **HTTP**,
the same protocol a browser uses, and sends data as **JSON** text.

One HTTP exchange is always the same shape: a **request** goes out, a **response** comes back.

```mermaid
flowchart LR
    subgraph REQ["Request"]
        direction TB
        R1["method + url<br/>GET /orders/7"]
        R2["headers<br/>X-Api-Key: ...<br/>Accept: application/json"]
        R3["body (optional)<br/>JSON for POST and PUT"]
    end
    subgraph RES["Response"]
        direction TB
        S1["status code<br/>200, 404, 500 ..."]
        S2["headers<br/>Content-Type: application/json"]
        S3["body<br/>the JSON you asked for"]
    end
    REQ -- "over the network" --> RES
```

With an API, **you ask and the server answers**. That is fine when you know *when* to ask. Often
you do not: when will the ERP release the next production order? You could ask every ten seconds
(that is called **polling**), which is wasteful and still up to ten seconds late.

A **webhook** turns the direction around. You give the other system a URL of yours, and it calls
**you**, with an HTTP POST, at the moment something happens. A webhook is nothing more than an
API call in the other direction, but that small change has big consequences:

```mermaid
sequenceDiagram
    participant You as Your service
    participant ERP as Other system
    Note over You,ERP: API call: you decide when
    You->>ERP: GET /orders/7
    ERP-->>You: 200 + the order
    Note over You,ERP: Webhook: they decide when
    ERP->>You: POST /webhooks/erp  { "id": "evt_1", "type": "order.released" }
    You-->>ERP: 202 Accepted
    ERP->>You: the same event again (they did not see your answer in time)
    You-->>ERP: 200 OK, already have it
```

- **Anybody on the network can call your webhook URL.** So every delivery carries a
  **signature**, and you check it before you believe a single byte.
- **The sender retries** when it gets no answer. So the same event **will** arrive twice some
  day, and your code has to notice and do the work only once. This is called **at-least-once
  delivery**, and handling it is called being **idempotent**.
- **The sender is waiting** while you work. So you answer within milliseconds: check, store,
  say "accepted", and do the real work afterwards.

Calling an API has its own three rules: **look at the status code** (HttpClient does not throw
for a 404 or a 500), **never assume one call returns everything** (large lists come in pages),
and **make writes safe to repeat**, because when a POST times out you do not know whether the
order was created or not.

### Key terms

| Term | Meaning |
|---|---|
| **Endpoint** | One address of an API together with a method: `GET /orders/{id}`. |
| **Method (verb)** | What you want done: `GET` read, `POST` create or "do", `PUT` replace, `PATCH` change part, `DELETE` remove. |
| **Status code** | The three-digit result. 2xx worked, 4xx *you* sent something wrong, 5xx *the server* failed. |
| **Header** | A name and value that travel with a request or response, next to the body: who you are, which format, which signature. |
| **JSON** | The text format for data: `{ "id": 7, "product": "Valve" }`. |
| **API key** | A secret text that identifies the calling program, usually sent in a header. |
| **Typed client** | One class that hides the URLs, headers and JSON of one API behind normal C# methods. |
| **Paging** | Returning a long list in pieces. A **cursor** is the bookmark the server hands you for the next piece. |
| **Idempotent** | Doing it twice has the same effect as doing it once. |
| **Idempotency key** | A unique text the client invents for one logical operation and sends with every attempt, so the server can recognise a repeat. |
| **Webhook** | An HTTP POST that another system sends to your URL when something happens. |
| **HMAC** | A fingerprint of a message that can only be produced by someone who has the shared secret. |
| **Replay attack** | Recording a genuine, correctly signed message and sending it again later. A timestamp inside the signed data stops it. |
| **At-least-once delivery** | The sender repeats until it sees a success answer. Nothing is lost, but duplicates happen. |
<!-- plain-words:end -->

> **On .NET Framework:** everything in this module runs there. `HttpClient` lives in the
> `System.Net.Http` assembly (add the reference), JSON is done with **Json.NET**
> (`Newtonsoft.Json`), and there is no built-in `IHttpClientFactory`, so you keep **one**
> `HttpClient` per API for the life of the process. The web side is **ASP.NET Web API 2**
> instead of ASP.NET Core. Each difference is shown below, next to the modern version.

## What you need

Nothing new to install, and **no network**: the tests use a fake server (`Support/Http.cs`), a
small `HttpMessageHandler` that answers in place of the real one. That is also the technique you
will use at work to test code that calls an API.

The project uses one NuGet package, `Newtonsoft.Json`, which `dotnet build` restores for you.

## The short version, for experienced developers

- `HttpClient` only throws when **no response** arrived (DNS, connection, timeout). For 4xx and
  5xx you get a normal response and must check `StatusCode`. Read the body before you throw: it
  usually says what was wrong.
- Wrap each remote API in a **typed client**. Map 404 on a "get by id" to `null` (or a `Try`
  pattern), validation errors to a specific exception with the field messages, everything else to
  one exception type that keeps status and body.
- `GET`, `PUT` and `DELETE` are idempotent by definition, `POST` is not. Send an
  **`Idempotency-Key`** header with every POST that creates something, and reuse the **same** key
  when you retry.
- Lists are paged. Follow the **cursor** until the server says there is no next page.
- A webhook receiver does four things in a fixed order: **verify the signature over the raw
  bytes**, validate the shape, **deduplicate by event id**, **enqueue and answer 2xx**.
- Signature: `HMAC-SHA256(secret, timestamp + "." + body)`, compared in **constant time**, and
  refused when the timestamp is more than a few minutes off.
- A webhook sender signs, treats any 2xx as delivered, retries everything else with growing
  delays, gives up after a fixed number of attempts, and switches a subscription off on `410 Gone`.

## Status codes you must know by heart

| Code | Name | What it means for the caller |
|---|---|---|
| 200 | OK | Worked, the answer is in the body. |
| 201 | Created | Worked, something new exists. The body or the `Location` header says where. |
| 202 | Accepted | Received, will be processed later. The normal answer of a webhook receiver. |
| 204 | No Content | Worked, there is no body. |
| 400 | Bad Request | Your request is malformed or invalid. **Do not retry unchanged.** |
| 401 | Unauthorized | You did not prove who you are (missing or wrong key, bad signature). |
| 403 | Forbidden | I know who you are, and you may not do this. |
| 404 | Not Found | No such thing at this address. |
| 409 | Conflict | It clashes with the current state (already exists, wrong version). |
| 410 | Gone | Was here, is deliberately removed. Webhook senders stop sending. |
| 422 | Unprocessable Entity | Well-formed, but the content breaks a rule. Many APIs use it for validation errors. |
| 429 | Too Many Requests | Slow down. Look for a `Retry-After` header. **Retry later.** |
| 500 | Internal Server Error | The server has a bug or a bad day. Retrying may help. |
| 502 / 503 / 504 | Bad Gateway / Service Unavailable / Gateway Timeout | Something between you and the work is down or too slow. **Retry later.** |

The rule behind the table: **4xx means fix the request, 5xx and 429 mean try again later.**
Module 24 turns that rule into retry code with backoff and jitter.

## Methods and what is safe to repeat

| Method | Typical use | Safe to repeat? |
|---|---|---|
| `GET` | read | yes, it changes nothing |
| `PUT` | replace the thing at this address with this body | yes, the end state is the same |
| `DELETE` | remove the thing at this address | yes, gone stays gone |
| `PATCH` | change some fields | depends on the change ("set to 5" yes, "add 5" no) |
| `POST` | create something, or trigger an action | **no**, unless you send an idempotency key |

This matters the moment anything goes wrong. Your `POST /orders` times out. Did the order reach
the server? You cannot know. Without an idempotency key your choices are "maybe lose the order"
or "maybe create it twice". With a key you simply send it again:

```mermaid
sequenceDiagram
    participant C as Your client
    participant S as Orders API
    C->>S: POST /orders   Idempotency-Key: 7f3a
    Note over S: creates order 12,<br/>remembers 7f3a → order 12
    S--xC: 201 Created (lost on the way: timeout)
    C->>S: POST /orders   Idempotency-Key: 7f3a   (same key!)
    Note over S: knows 7f3a,<br/>creates nothing
    S-->>C: 201 Created, order 12
```

## Calling an API: modern .NET and .NET Framework

The request code is identical on both. What differs is where the `HttpClient` comes from and
which JSON library you use.

| | Modern .NET | .NET Framework 4.8 |
|---|---|---|
| Get an `HttpClient` | `IHttpClientFactory` or a typed client registered with `AddHttpClient<T>()` (module 13) | one `static readonly HttpClient` per API, created at startup. Never `new HttpClient()` per call |
| Base address and timeout | in the `AddHttpClient` registration | set once on that static instance |
| JSON | `System.Text.Json`, `ReadFromJsonAsync<T>()` | Json.NET: `JsonConvert.DeserializeObject<T>(text)` |
| TLS version | the operating system decides | the same **if** the app targets 4.7 or later. Older apps often need `ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12` at startup |
| Connections per host | no practical limit | **2** in a console app or Windows service. Raise `ServicePointManager.DefaultConnectionLimit` at startup, or parallel calls queue up behind each other |
| DNS changes with a long-lived client | the factory recycles handlers | set `ServicePointManager.FindServicePoint(uri).ConnectionLeaseTimeout` |
| `Microsoft.Extensions.Http` | built in | the NuGet package also works on Framework 4.6.2+, if your team uses `Microsoft.Extensions.DependencyInjection` (module 22) |

Two traps that are the same on both:

- `await` in library code gets `.ConfigureAwait(false)` on Framework (module 22, exercise 4).
  The solutions here do that, so the client is safe to call from MVC 5, Web API 2 and WinForms.
- HttpClient reports **its own timeout** as a `TaskCanceledException`, exactly like a
  cancellation you asked for. Tell them apart with `ct.IsCancellationRequested`.

## Building an API: ASP.NET Core and Web API 2 side by side

You will read and write both shapes. They express the same four things: route, input, work,
status code.

**ASP.NET Core (minimal API, module 09):**

```csharp
app.MapGet("/orders/{id:int}", async (int id, IOrderStore store) =>
{
    var order = await store.FindAsync(id);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.MapPost("/orders", async (NewOrder input, IOrderStore store) =>
{
    if (input.Quantity <= 0)
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["quantity"] = new[] { "must be greater than 0" },
        });

    var order = await store.AddAsync(input);
    return Results.Created($"/orders/{order.Id}", order);
});
```

**ASP.NET Web API 2 (.NET Framework):**

```csharp
[RoutePrefix("orders")]
public class OrdersController : ApiController
{
    private readonly IOrderStore _store;

    public OrdersController(IOrderStore store)      // needs a dependency resolver, module 22 exercise 5
    {
        _store = store;
    }

    [HttpGet, Route("{id:int}", Name = "GetOrder")]
    public async Task<IHttpActionResult> Get(int id)
    {
        var order = await _store.FindAsync(id);
        if (order == null) return NotFound();
        return Ok(order);
    }

    [HttpPost, Route("")]
    public async Task<IHttpActionResult> Post(NewOrder input)
    {
        if (input == null) return BadRequest("A body is required.");
        if (input.Quantity <= 0) ModelState.AddModelError("quantity", "must be greater than 0");
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var order = await _store.AddAsync(input);
        return CreatedAtRoute("GetOrder", new { id = order.Id }, order);
    }
}
```

| | ASP.NET Core | Web API 2 |
|---|---|---|
| Where routes are declared | `app.MapGet(...)` or `[HttpGet("...")]` on a controller | `[Route]` attributes, switched on with `config.MapHttpAttributeRoutes()` in `WebApiConfig` |
| Controller base class | `ControllerBase` | `ApiController` |
| Result type | `IResult` / `IActionResult` | `IHttpActionResult` |
| JSON serializer | `System.Text.Json`, camelCase by default | Json.NET, **PascalCase by default**. Set `CamelCasePropertyNamesContractResolver` in `WebApiConfig` if clients expect camelCase |
| Validation error body | problem details: `{ "title": ..., "errors": { "quantity": [...] } }` | `{ "Message": "The request is invalid.", "ModelState": { "quantity": [...] } }` |
| Cross-cutting code (auth, logging) | middleware and endpoint filters | `DelegatingHandler` and action filters |
| Hosting | Kestrel, anywhere | IIS (`System.Web`), or self-hosted with OWIN |

Do not mix up **Web API 2** controllers (`ApiController`, namespace `System.Web.Http`) with
**MVC 5** controllers (`Controller`, namespace `System.Web.Mvc`). They live in the same project,
look alike, and have separate routing, filters and dependency resolvers.

## Hosting a webhook receiver

Exercise 5 has you write the logic as a plain class: bytes and headers in, status code out. The
web framework part is then a few lines. The one thing that must be right is that you read the
**raw bytes**. The signature was calculated over exactly those bytes. If you let the framework
turn the body into an object and then serialize it again, spacing and property order change and
the signature never matches.

**ASP.NET Core:**

```csharp
app.MapPost("/webhooks/erp", async (HttpRequest http, WebhookReceiver receiver) =>
{
    using var buffer = new MemoryStream();
    await http.Body.CopyToAsync(buffer);

    var headers = http.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());
    var status = receiver.Handle(new WebhookRequest(buffer.ToArray(), headers));
    return Results.StatusCode(status);
});
```

**Web API 2:**

```csharp
public class WebhooksController : ApiController
{
    private readonly WebhookReceiver _receiver;

    public WebhooksController(WebhookReceiver receiver)
    {
        _receiver = receiver;
    }

    [HttpPost, Route("webhooks/erp")]
    public async Task<IHttpActionResult> Receive()          // no parameter: nothing may read the body before us
    {
        var body = await Request.Content.ReadAsByteArrayAsync();

        var headers = Request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value));
        var status = _receiver.Handle(new WebhookRequest(body, headers));
        return StatusCode((HttpStatusCode)status);
    }
}
```

In both, the queue behind `IWorkQueue` must survive a restart in real life: a database table or
a message queue, not a list in memory. Module 25 builds that (the "inbox" pattern).

## Run it

```bash
make examples M=23     # Windows: .\course examples 23    the tour in Examples/ApiTour.cs
make test M=23         # Windows: .\course test 23        your exercises
make solutions M=23    # Windows: .\course solutions 23   the reference solutions
```

Read `Examples/ApiTour.cs` first. It shows a raw request and response, why a 500 does not throw,
Json.NET in six lines, URL escaping, what an HMAC is, and how a timeout shows up.

## Exercises, step by step

The files are in `Exercises/`. Like module 22, everything is C# 7.3, and on Windows every test
runs on .NET Framework 4.8 and on .NET 10.

Exercises 1 to 3 are the **calling** side (one file, `OrdersApiClient.cs`). Exercises 4 to 6 are
the **webhook** side: sign and verify, receive, send.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

The support types you will use are small. Read them once: `Support/Api.cs` (`Order`, `NewOrder`,
`ApiException`, `ApiValidationException`, `DeliveryResult`) and `Support/Webhooks.cs`
(`WebhookRequest`, `IEventLog`, `IWorkQueue`, `Subscription`).

### Exercise 1 · Read one thing: `CreateRequest` and `GetOrderAsync`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

The smallest useful API call: ask for one order by its id, and turn the three kinds of answer
into three things a C# caller can work with. File: `Exercises/OrdersApiClient.cs`.

**New ideas you will use**

- `new HttpRequestMessage(HttpMethod.Get, "orders/7")`: a request you can add headers to before sending. A relative url is appended to the client's `BaseAddress`.
- `request.Headers.Add("X-Api-Key", key)`: any header by name. Well-known headers also have typed properties: `request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"))`.
- `await _http.SendAsync(request, ct)` returns an `HttpResponseMessage` for **every** status code.
- `response.StatusCode` is the enum `HttpStatusCode` (`OK`, `NotFound`, ...). Cast to `int` for the number.
- `await response.Content.ReadAsStringAsync()` gives the body as text.
- `JsonConvert.DeserializeObject<Order>(text)` turns JSON text into an object.
- Requests and responses are `IDisposable` (module 06): `using (...) { }`.

**A plan in plain words**

1. `CreateRequest`: make the message, add the two headers, return it.
2. `GetOrderAsync`: create the request for `"orders/" + id` and send it, both in `using` blocks.
3. Status 404: return `null`.
4. Read the body as text.
5. Status is not 200: throw `ApiException` with the status code and that text.
6. Otherwise deserialize the text into an `Order` and return it.

<details>
<summary>Hint 1</summary>

Two `using` statements can share one block:

```csharp
using (var request = CreateRequest(HttpMethod.Get, "orders/" + id))
using (var response = await _http.SendAsync(request, ct).ConfigureAwait(false))
{
    ...
}
```

</details>

<details>
<summary>Hint 2</summary>

`if (response.StatusCode == HttpStatusCode.NotFound) return null;`

</details>

<details>
<summary>Hint 3</summary>

Read the body **before** deciding, so the exception can carry it:
`if (response.StatusCode != HttpStatusCode.OK) throw new ApiException(response.StatusCode, body);`

</details>

**Common mistakes**

- Calling `response.EnsureSuccessStatusCode()`. It throws for the 404 too, and its exception has lost the body.
- Treating "anything that is not an error" as success. A `204 No Content` to "get order 7" has no order in it. Accept exactly what the API documents, here 200.
- A leading slash: `"/orders/7"`. With a base address like `https://host/api/v2/` the slash throws away `/api/v2/`. Base address **ends** with a slash, relative urls **do not start** with one.
- Putting the api key in the url (`?apiKey=...`). Urls end up in logs and browser histories; headers usually do not.

**Check it:** `make test M=23 EX=1` &nbsp;·&nbsp; Windows: `.\course test 23 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Create something safely: `CreateOrderAsync`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

A POST with a JSON body, an idempotency key so that a retry cannot create a second order, and a
validation answer that the caller can show field by field. File: `Exercises/OrdersApiClient.cs`.

**New ideas you will use**

- `JsonConvert.SerializeObject(order)` turns an object into JSON text.
- `new StringContent(json, Encoding.UTF8, "application/json")` is a request body. The third argument becomes the `Content-Type` header, which tells the server how to read the body.
- The `Idempotency-Key` header is a plain request header: `request.Headers.Add(...)`.
- `JObject.Parse(text)` reads JSON without a class. `obj["errors"]` is `null` when the property is missing, and `token.ToObject<Dictionary<string, string[]>>()` converts a piece of it.
- `?.` and `??` (module 02) handle "missing" in one expression.
- 422 has no name in Framework's `HttpStatusCode` enum, so compare the number: `(int)response.StatusCode == 422`.

**A plan in plain words**

1. Create the request with `CreateRequest(HttpMethod.Post, "orders")`, so the api key is there.
2. Add the `Idempotency-Key` header and set `request.Content` to the serialized order.
3. Send, then read the body as text.
4. 201: deserialize an `Order` and return it.
5. 400 or 422: parse the body, take its `errors` object as a dictionary (an empty dictionary if there is none) and throw `ApiValidationException`.
6. Anything else: throw `ApiException`.

<details>
<summary>Hint 1</summary>

```csharp
request.Content = new StringContent(JsonConvert.SerializeObject(order), Encoding.UTF8, "application/json");
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
var errors = JObject.Parse(body)["errors"]?.ToObject<Dictionary<string, string[]>>()
             ?? new Dictionary<string, string[]>();
```

</details>

<details>
<summary>Hint 3</summary>

`ApiValidationException` derives from `ApiException`. Check for 400/422 **before** the general
`throw new ApiException(...)`.

</details>

**Common mistakes**

- Creating the idempotency key **inside** this method with `Guid.NewGuid()`. Then every retry gets a new key and the protection is gone. The key belongs to the *operation*, so the caller makes it once and passes it in. Even better, derive it from business data: "ERP order 4711, line 2".
- Trying to add `Content-Type` with `request.Headers.Add`. It is a *content* header and that call throws. `StringContent` sets it for you.
- Retrying a 400. The request is wrong; sending it again gives the same answer.
- Catching `ApiException` in the caller and missing that the more specific `ApiValidationException` must be caught first.

**Check it:** `make test M=23 EX=2` &nbsp;·&nbsp; Windows: `.\course test 23 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Read everything: `GetAllOrdersAsync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

No serious API returns 80,000 orders in one response. It returns a page and a bookmark. Your job
is to keep turning pages until there is no bookmark. File: `Exercises/OrdersApiClient.cs`.

**New ideas you will use**

- A page looks like `{ "items": [ ... ], "nextCursor": "abc" }`. On the last page `nextCursor` is `null`.
- `do { ... } while (cursor != null);` runs the body at least once, which fits: there is always a first page.
- `Uri.EscapeDataString(text)` makes any text safe to put in a url. A cursor is opaque: it can contain `&`, `=`, spaces, anything.
- `page["items"].ToObject<List<Order>>()` and `(string)page["nextCursor"]` (JSON null becomes C# null).
- `list.AddRange(otherList)` appends all items.

**A plan in plain words**

1. Start with an empty list and `cursor = null`.
2. Build the url: `orders?limit=100`, plus `&cursor=<escaped cursor>` when there is a cursor.
3. Send a GET built with `CreateRequest`. Not 200: throw `ApiException`.
4. Parse the body. Add its items to the list. Remember its `nextCursor`.
5. Repeat from step 2 while the cursor is not null. Then return the list.

<details>
<summary>Hint 1</summary>

```csharp
var url = "orders?limit=100";
if (cursor != null) url += "&cursor=" + Uri.EscapeDataString(cursor);
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
var page = JObject.Parse(body);
all.AddRange(page["items"].ToObject<List<Order>>());
cursor = (string)page["nextCursor"];
```

</details>

**Common mistakes**

- Stopping when a page has fewer than 100 items, or when it is empty. Only the cursor says whether there is more; servers are allowed to return short pages.
- Not escaping the cursor. It works for months, until a cursor contains a `+` or an `&`.
- Trying to understand or build cursors yourself. Send back exactly what you were given.
- Loading everything into memory when the caller only wanted to process items one by one. On modern .NET this method would return `IAsyncEnumerable<Order>` (module 04) and `yield return` each page's items. C# 7.3 has no async streams, so here it is a list.

**Check it:** `make test M=23 EX=3` &nbsp;·&nbsp; Windows: `.\course test 23 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Prove who sent it: `Sign` and `IsValid`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

The heart of every webhook integration. The sender and you share a secret. The sender puts a
fingerprint of "timestamp + body" in a header; you calculate the same fingerprint and compare.
File: `Exercises/WebhookSignature.cs`. The two private helpers in that file, `ComputeHex` and
`FixedTimeEquals`, are part of this exercise.

The header looks like this: `X-Signature: t=1767225600,v1=945dff32...76ae`

**New ideas you will use**

- `new HMACSHA256(keyBytes)` with `hmac.ComputeHash(bytes)` gives 32 bytes. It is `IDisposable`.
- `Encoding.UTF8.GetBytes(text)` turns text into bytes. Hashes work on bytes, never on strings.
- The signed bytes are the timestamp as text, then `.`, then the body bytes **exactly as received**. `Buffer.BlockCopy(source, 0, target, offset, count)` copies one byte array into another.
- `b.ToString("x2")` formats one byte as two lower-case hex characters.
- **Unix time**: seconds since 1 January 1970 UTC. `now.ToUnixTimeSeconds()` on a `DateTimeOffset`.
- `long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n)`: digits only, no signs, no spaces.
- `text.Split(new[] { '=' }, 2)` splits at the **first** `=` only.
- **Constant-time comparison**: compare every character and collect the differences with `|=` and `^`, in place of `==`, which stops at the first difference.

**A plan in plain words**

1. `ComputeHex`: build one byte array from `"<timestamp>."` and the body. Hash it with HMAC-SHA256, keyed with the secret's UTF-8 bytes. Return the hash as lower-case hex.
2. `Sign`: return `"t=" + timestamp + ",v1=" + ComputeHex(...)`.
3. `FixedTimeEquals`: different lengths are false. Otherwise loop over **all** characters, OR-ing `expected[i] ^ received[i]` into one number, and return whether it stayed 0.
4. `IsValid`: null header is false. Split on `,`, then each part at the first `=`. Pick out `t` and `v1`. Anything missing or malformed is false.
5. Parse `t`. If it is further than `tolerance` from `now`, in either direction, return false.
6. Compute the expected hex from the body, the secret and **the timestamp from the header**, and compare it to `v1` with `FixedTimeEquals`.

<details>
<summary>Hint 1</summary>

```csharp
var prefix = Encoding.UTF8.GetBytes(timestamp.ToString(CultureInfo.InvariantCulture) + ".");
var signed = new byte[prefix.Length + body.Length];
Buffer.BlockCopy(prefix, 0, signed, 0, prefix.Length);
Buffer.BlockCopy(body, 0, signed, prefix.Length, body.Length);
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
var hex = new StringBuilder(hash.Length * 2);
foreach (var b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
```

</details>

<details>
<summary>Hint 3</summary>

```csharp
var age = now.ToUnixTimeSeconds() - timestamp;
if (Math.Abs(age) > tolerance.TotalSeconds) return false;
```

</details>

<details>
<summary>Hint 4</summary>

```csharp
var difference = 0;
for (var i = 0; i < expected.Length; i++) difference |= expected[i] ^ received[i];
return difference == 0;
```

</details>

**Common mistakes**

- Signing only the body. Then a recorded message stays valid forever. With the timestamp **inside** the signed bytes, an attacker cannot freshen it up: changing `t` breaks the signature (one of the tests does exactly that).
- Converting the body to a string and back, or deserializing and re-serializing it, before hashing. One changed space gives a completely different hash.
- Comparing with `==` or `string.Equals`. They return at the first wrong character, so response times leak how much of a guess was right. It sounds theoretical; it is a standard audit finding.
- Upper-case hex on one side and lower-case on the other. Agree on one (here: lower) and never "fix" it with a case-insensitive compare of a secret.
- Throwing on a malformed header. Garbage from the internet is normal input here: return false.

On modern .NET two helpers do the busywork: `Convert.ToHexString(bytes)` and
`CryptographicOperations.FixedTimeEquals(a, b)`. Neither exists on .NET Framework, which is why
you write them once by hand here.

**Check it:** `make test M=23 EX=4` &nbsp;·&nbsp; Windows: `.\course test 23 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Receive a webhook: `WebhookReceiver.Handle`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Bytes and headers come in, one status code goes out. The order of the four checks is the whole
exercise, and each one exists because of a real failure. File: `Exercises/WebhookReceiver.cs`.

**New ideas you will use**

- `request.Headers.TryGetValue("X-Signature", out var signature)`: false when the header is missing. The dictionary ignores upper and lower case, as HTTP header names require.
- The clock is injected as `Func<DateTimeOffset>`: call `_clock()` for "now". Tests pass a fixed time (module 11).
- `JObject.Parse(text)` throws a `JsonException` for text that is not a JSON object.
- `token?.Type == JTokenType.String` checks that a property exists **and** is text, before you cast it.
- `_log.TryAdd(id)` returns `false` when this id was recorded before.
- **202 Accepted** says "I have it and will process it". **200 OK** for a duplicate says "nothing to do, stop retrying".

**A plan in plain words**

1. No `X-Signature` header: 401.
2. `WebhookSignature.IsValid(body, signature, _secret, _clock(), Tolerance)` is false: 401.
3. Turn the body into text and parse it inside a `try`. A `JsonException`: 400.
4. Read `id` and `type`. Either one missing, empty or not text: 400.
5. `_log.TryAdd(id)` is false: 200, and do nothing else.
6. `_queue.Enqueue(id, type, json)` and return 202.

<details>
<summary>Hint 1</summary>

```csharp
if (!request.Headers.TryGetValue("X-Signature", out var signature)) return 401;
```

</details>

<details>
<summary>Hint 2</summary>

Declare `string id; string type;` before the `try`, assign them inside, and `return 400;` in
`catch (JsonException)`.

</details>

<details>
<summary>Hint 3</summary>

```csharp
id = body["id"]?.Type == JTokenType.String ? (string)body["id"] : null;
```

</details>

**Common mistakes**

- Parsing the JSON first "to find out which customer it is", and verifying afterwards. Until the signature is checked, the body is text written by a stranger. Verify, then parse.
- Answering a duplicate with an error such as 409. The sender then retries the duplicate for hours. A duplicate is a success from the sender's point of view.
- Doing the real work (database updates, calls to other systems) before answering. Senders typically give you a few seconds, then they count a failure and send again, while your first attempt is still running.
- Recording the event id before the checks pass. A forged request could then "use up" the id of a genuine event that has not arrived yet. One test checks this.
- Catching `Exception`. Only "this is not JSON" is a 400. A failing queue or database must surface as a 500, so that the sender tries again later.

**Check it:** `make test M=23 EX=5` &nbsp;·&nbsp; Windows: `.\course test 23 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Send a webhook: `WebhookSender.DeliverAsync`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Now you are the other side: your system announces "batch B-17 is complete" to a subscriber's
URL. You make **one** attempt and report what should happen next. A scheduler outside this
method (modules 14 and 26) calls you again when a retry is due. File: `Exercises/WebhookSender.cs`.

**New ideas you will use**

- `new ByteArrayContent(bytes)` sends exactly those bytes. Sign the **same array** you send.
- `request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" }`.
- `response.IsSuccessStatusCode` is true for 200 to 299.
- `catch (HttpRequestException)`: no connection, DNS failure, connection dropped.
- `catch (TaskCanceledException) when (!ct.IsCancellationRequested)`: an **exception filter** (C# 6). It catches HttpClient's own timeout and lets a cancellation that the caller asked for pass through.
- `DeliveryResult(outcome)` and `DeliveryResult(DeliveryOutcome.Retry, delay)`.
- `RetryDelays` is given: 1 minute, 5 minutes, 30 minutes, 2 hours.

**A plan in plain words**

1. Turn the JSON into UTF-8 bytes once.
2. Build a POST to `subscription.Url` with those bytes as content and the content type set.
3. Add `X-Event-Id`, `X-Event-Type` and `X-Signature` (signed with the subscription's secret and `_clock()` as Unix seconds).
4. Send inside a `try`. Any 2xx: return `Delivered`. 410: set `subscription.Active = false` and return `Gone`.
5. Catch the two "no answer" exceptions and do nothing in the handlers.
6. Whatever reaches the end is a failure: `GaveUp` if `attempt` is past the last delay, otherwise `Retry` with `RetryDelays[attempt - 1]`.

<details>
<summary>Hint 1</summary>

```csharp
request.Headers.Add("X-Signature",
    WebhookSignature.Sign(body, subscription.Secret, _clock().ToUnixTimeSeconds()));
```

</details>

<details>
<summary>Hint 2</summary>

Let all failure paths fall out of the `try` to **one** place after it. A failure status, a
network error and a timeout then share the same two lines.

</details>

<details>
<summary>Hint 3</summary>

```csharp
if (attempt > RetryDelays.Length) return new DeliveryResult(DeliveryOutcome.GaveUp);
return new DeliveryResult(DeliveryOutcome.Retry, RetryDelays[attempt - 1]);
```

</details>

**Common mistakes**

- Retrying in a loop inside this method with `Task.Delay`. A two-hour delay does not survive a restart of your service. The next attempt time belongs in a database row, which is what module 26 builds.
- Signing the JSON string and then sending content that was encoded separately. Sign and send the same byte array.
- A new event id for each attempt. The id is what lets the receiver recognise the duplicate (exercise 5). Same event, same id, every time.
- Catching `OperationCanceledException` without the filter. Then shutting down your service looks like "delivery failed, retry", and shutdown hangs or work is lost.
- Retrying forever. After the last attempt, mark the delivery as failed where a human can see it and replay it.
- Following redirects or sending to internal addresses (`http://localhost`, `http://10.x.x.x`) because a subscriber entered them. Validate subscription URLs when they are registered.

**Check it:** `make test M=23 EX=6` &nbsp;·&nbsp; Windows: `.\course test 23 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

---

## Things a senior would point out

- **Design for the timeout, because it is the only case where you know nothing.** A 400 tells you
  it failed, a 201 tells you it worked. A timeout tells you neither. Every write you send to
  another system needs an answer to "what if I must send this again?": an idempotency key, a
  natural key the server enforces as unique, or a "look it up first" step.
- **Webhooks are a hint, the API is the truth.** Events can be lost for longer than the sender
  retries, and they can arrive out of order ("order.updated" before "order.created"). Robust
  integrations treat the event as "something changed, go and fetch the current state", and run a
  periodic **reconciliation** job that pages through the API (exercise 3) to catch what was
  missed. Module 25 goes deep on this.
- **Keep the raw payload.** Store every received webhook body with its headers and arrival time
  before processing. When a mapping bug is found three weeks later, you replay the stored events
  through the fixed code. Without them you write an apologetic email.
- **Secrets rotate.** A real receiver accepts signatures from two secrets for a while (old and
  new), which is why the header format has a version (`v1=`) and room for several values.
- **Time needs to be right.** Signature tolerance depends on both clocks. A plant-floor server
  that has drifted eight minutes rejects every webhook. Check time synchronisation before
  debugging signatures.
- **Version your API from the first day** (`/v1/orders`), and only ever *add* fields. Clients
  must ignore fields they do not know (Json.NET and System.Text.Json both do by default).
  Removing or renaming a field is a new version.
- **Return errors in one consistent shape.** ASP.NET Core produces "problem details"
  (`application/problem+json`, RFC 9457). Web API 2 produces its own `Message`/`ModelState`
  shape. If you maintain a Framework API that modern clients call, consider emitting problem
  details there too, with a small exception filter.
- **Log both directions with a correlation id.** Send an `X-Correlation-Id` header on outgoing
  calls, log it, and log the one you receive. "Which call was that?" should be a search and
  never an afternoon (module 12).
- **Never log secrets, api keys or full signatures.** Log the event id, type, status code and
  duration.
- **In a factory, the network is not the internet.** Calls cross firewalls, proxies and
  sometimes a DMZ between the office network and the plant network. Inbound webhooks from a
  cloud system to a plant server are often simply not allowed; the usual answer is an outbound
  connection from the plant (polling, or a queue that the plant side reads). Ask the network
  team before you design.

**Where next:** module 24 adds retries with backoff and jitter and goes deep on idempotency.
Module 25 makes the receiver's queue and the sender's outbox durable.
