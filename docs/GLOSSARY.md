# Glossary

Every key term used in the course, in plain words, with the module that explains it.
Generated from the "Key terms" tables of the module READMEs.

[#](#symbols) · [A](#a) · [B](#b) · [C](#c) · [D](#d) · [E](#e) · [F](#f) · [G](#g) · [H](#h) · [I](#i) · [J](#j) · [K](#k) · [L](#l) · [M](#m) · [N](#n) · [O](#o) · [P](#p) · [Q](#q) · [R](#r) · [S](#s) · [T](#t) · [U](#u) · [V](#v) · [W](#w)


## Symbols

| Term | Meaning | Explained in |
| --- | --- | --- |
| **`?.`** | "if the left side is null, stop and give null; otherwise carry on" | [02](../modules/02-types-records-nullability/README.md) |
| **`??`** | "use the left side, unless it is null, then use the right side" | [02](../modules/02-types-records-nullability/README.md) |

## A

| Term | Meaning | Explained in |
| --- | --- | --- |
| **`ActivitySource`** | the object that creates activities (spans) | [12](../modules/12-logging-observability/README.md) |
| **ADO.NET** | the basic .NET database classes: connection, command, parameter, reader, transaction | [21](../modules/21-sql-server/README.md) |
| **aggregate** | boil many items down to one value: `Sum`, `Count`, `Min`, `Max`, `Average` | [03](../modules/03-linq/README.md) |
| **aggregate** | an object (with its parts) that is changed only through its own methods | [18](../modules/18-architecture/README.md) |
| **allocation** | reserving heap memory for a new object | [15](../modules/15-performance/README.md) |
| **ambient value** | a value that code can read without it being passed as a parameter, such as the current trace context | [29](../modules/29-windows-services-operations/README.md) |
| **ambiguous time** | a local time that happens twice: the hour repeated in autumn | [31](../modules/31-time-clocks-units/README.md) |
| **API** | the set of operations one piece of software offers to another | [Start here](START-HERE.md) |
| **API key** | a secret text that identifies the calling program, sent in a header | [23](../modules/23-apis-webhooks/README.md) |
| **application pool** | the IIS worker process that runs a web application, and its settings | [22](../modules/22-dotnet-framework/README.md) |
| **`APPLY`** | "for each row on the left, run this small query": `CROSS APPLY` and `OUTER APPLY` | [36](../modules/36-advanced-tsql/README.md) |
| **array / `List<T>`** | an ordered row of values. An array has a fixed length, a list can grow | [01](../modules/01-syntax-refresh/README.md) |
| **`ArrayPool<T>`** | a shared stock of reusable arrays | [15](../modules/15-performance/README.md) |
| **assertion** | the check itself: `Assert.Equal(expected, actual)` | [11](../modules/11-testing/README.md) |
| **async stream (`IAsyncEnumerable<T>`)** | a sequence whose items arrive over time; read it with `await foreach` | [04](../modules/04-async-await/README.md) |
| **asynchronous** | start something, and be free to do other things until it finishes | [04](../modules/04-async-await/README.md) |
| **AsyncLocal** | a variable whose value belongs to the current flow of async work and follows it across awaits and threads | [29](../modules/29-windows-services-operations/README.md) |
| **at-least-once delivery** | the sender repeats until it sees success: nothing is lost, but duplicates happen | [23](../modules/23-apis-webhooks/README.md) |
| **atomic** | indivisible: nobody can observe it half done | [16](../modules/16-concurrency-channels/README.md) |
| **attribute** | a `[Marker]` on a declaration that tools can look for | [17](../modules/17-source-generators/README.md) |
| **audit trail** | an append-only record of who changed what, when, from what to what, and why | [32](../modules/32-fail-safe-design/README.md) |
| **authentication** | establishing who the caller is | [19](../modules/19-security-auth/README.md) |
| **authorization** | deciding what that caller may do | [19](../modules/19-security-auth/README.md) |
| **`await`** | pause here until the task finishes, without blocking the thread | [04](../modules/04-async-await/README.md) |

## B

| Term | Meaning | Explained in |
| --- | --- | --- |
| **backfill** | copying existing data into a new column or table, in small batches | [33](../modules/33-versioning-rollout/README.md) |
| **`BackgroundService`** | base class for long-running work; you override `ExecuteAsync` | [14](../modules/14-background-services/README.md) |
| **backpressure** | making producers wait when consumers cannot keep up | [14](../modules/14-background-services/README.md) |
| **backpressure** | slowing producers down when consumers cannot keep up | [16](../modules/16-concurrency-channels/README.md) |
| **backward compatible** | new code still works with old data and old senders | [33](../modules/33-versioning-rollout/README.md) |
| **batch** | several operations sent to another system together, in one round trip | [27](../modules/27-batching-caching-loaders/README.md) |
| **bearer token** | "whoever carries this token is treated as its owner", so keep it secret | [19](../modules/19-security-auth/README.md) |
| **benchmark** | a careful measurement of speed and allocations | [15](../modules/15-performance/README.md) |
| **binding** | copying text settings onto the properties of a class, converting types | [08](../modules/08-configuration-options/README.md) |
| **binding redirect** | a config line telling .NET Framework to accept a different version of a library than the one asked for | [22](../modules/22-dotnet-framework/README.md) |
| **bisect** | finding the first bad version by testing the middle of the range, again and again | [35](../modules/35-production-debugging/README.md) |
| **blocking** | one session waiting for a lock that another holds | [37](../modules/37-sql-performance/README.md) |
| **blue/green deployment** | two installations side by side; traffic moves from one to the other in one step | [33](../modules/33-versioning-rollout/README.md) |
| **boundary** | an input where behaviour changes (exactly 2 kg, exactly 50.00). Where most bugs hide | [11](../modules/11-testing/README.md) |
| **bounded** | has a maximum size | [14](../modules/14-background-services/README.md) |
| **broker** | the server that holds messages between sender and receiver (RabbitMQ, Azure Service Bus, MSMQ) | [25](../modules/25-messaging-consistency/README.md) |
| **bug-for-bug compatible** | the new code reproduces the old code's mistakes, on purpose, until someone decides otherwise | [34](../modules/34-legacy-code/README.md) |
| **build** | running the compiler over a project | [Start here](START-HERE.md) |
| **bulk copy** | SQL Server's fast path for inserting thousands of rows in one operation | [21](../modules/21-sql-server/README.md) |
| **byte order (endianness)** | which byte of a multi-byte number comes first; big-endian is high byte first, a PC stores low byte first | [28](../modules/28-realtime-devices/README.md) |

## C

| Term | Meaning | Explained in |
| --- | --- | --- |
| **C#** | the programming language of this course | [Start here](START-HERE.md) |
| **cache** | a place where answers are kept for a while so that the same question needs no second trip | [27](../modules/27-batching-caching-loaders/README.md) |
| **cache stampede** | many callers recomputing the same missing cache entry at once | [16](../modules/16-concurrency-channels/README.md) |
| **cache-aside** | look in the cache first; on a miss load from the owner and keep the answer | [27](../modules/27-batching-caching-loaders/README.md) |
| **cancellation token** | a "please stop" signal that you pass into async methods | [04](../modules/04-async-await/README.md) |
| **captive dependency** | a short-lived object stuck inside a long-lived one | [07](../modules/07-dependency-injection/README.md) |
| **change data capture (CDC)** | SQL Server recording the *old and new values* of every change, from the log | [38](../modules/38-across-databases/README.md) |
| **change tracking** | EF remembering the original values of loaded entities so it can save only the differences | [10](../modules/10-efcore/README.md) |
| **change tracking** | SQL Server recording *which rows* of a table changed since a version number | [38](../modules/38-across-databases/README.md) |
| **`Channel<T>`** | an in-memory, thread-safe queue with async reading and writing | [14](../modules/14-background-services/README.md) |
| **characterize** | describe what code DOES, bugs included, not what it should do | [34](../modules/34-legacy-code/README.md) |
| **checkpoint** | saving how far a workflow has got after each step, so that another process can continue it | [26](../modules/26-state-machines-workflows/README.md) |
| **chunk** | one piece of something that was cut up because it was too big for one request or for memory | [27](../modules/27-batching-caching-loaders/README.md) |
| **circuit breaker** | stops calls to a failing service for a while | [13](../modules/13-http-resilience/README.md) |
| **claim** | one statement about the user: `role = admin` | [19](../modules/19-security-auth/README.md) |
| **class** | a blueprint that bundles data (properties) with the methods that work on it | [01](../modules/01-syntax-refresh/README.md) |
| **clock skew** | how far one device's clock is off from another's | [31](../modules/31-time-clocks-units/README.md) |
| **closure** | a lambda that captures and remembers outside variables | [05](../modules/05-generics-delegates/README.md) |
| **clustered index** | the table itself, stored sorted by its key (usually the primary key) | [37](../modules/37-sql-performance/README.md) |
| **command** | a request to change something. A **query** asks for data without changing anything | [18](../modules/18-architecture/README.md) |
| **compare-and-swap (CAS)** | "store the new value only if the old one is still there"; one indivisible step (`Interlocked.CompareExchange`) | [30](../modules/30-control-concurrency/README.md) |
| **compensation** | an action that undoes a completed step of a saga, such as releasing reserved material | [25](../modules/25-messaging-consistency/README.md) |
| **compile time** | while the compiler runs, before the program starts | [Start here](START-HERE.md) |
| **compiler** | the program that checks source code and turns it into a runnable program | [Start here](START-HERE.md) |
| **composition root** | the one place (usually `Program.cs`) where everything is registered | [07](../modules/07-dependency-injection/README.md) |
| **composition root** | the one place where interfaces are wired to implementations (DI registration) | [18](../modules/18-architecture/README.md) |
| **concurrent** | several things in progress during the same period | [04](../modules/04-async-await/README.md) |
| **configuration** | settings supplied from outside the code | [08](../modules/08-configuration-options/README.md) |
| **configuration layer** | one source of settings (defaults, file, environment, command line); later layers override earlier ones key by key | [29](../modules/29-windows-services-operations/README.md) |
| **connection pool** | open database connections kept ready and reused, so that opening one is cheap | [21](../modules/21-sql-server/README.md) |
| **connection string** | one line of text that says where the database server is and how to sign in | [21](../modules/21-sql-server/README.md) |
| **constant-time comparison** | a comparison whose duration does not reveal where the difference is | [19](../modules/19-security-auth/README.md) |
| **constant-time comparison** | comparing two secrets so that the time taken does not reveal where they differ | [23](../modules/23-apis-webhooks/README.md) |
| **constraint** | a rule the placeholder must satisfy: `where T : notnull`, `where T : INumber<T>` | [05](../modules/05-generics-delegates/README.md) |
| **container / image** | a running sealed box / the template it is started from | [20](../modules/20-deployment-containers/README.md) |
| **container / service provider** | the object that knows how to build everything | [07](../modules/07-dependency-injection/README.md) |
| **contract test** | a test that runs real messages from every version through today's code | [33](../modules/33-versioning-rollout/README.md) |
| **copy-on-write** | change data by building a changed copy and swapping one reference, never by editing in place | [30](../modules/30-control-concurrency/README.md) |
| **correlation id** | one id shared by all log lines of one request, to find them together | [12](../modules/12-logging-observability/README.md) |
| **counter / histogram** | a number that only goes up / a recorded spread of values | [12](../modules/12-logging-observability/README.md) |
| **covering index** | an index that contains every column a query needs, so the table is not touched | [37](../modules/37-sql-performance/README.md) |
| **CRC** | a checksum calculated from the data and sent with it, so the receiver can tell that bytes were damaged | [28](../modules/28-realtime-devices/README.md) |
| **critical section** | code that only one thread may run at a time | [16](../modules/16-concurrency-channels/README.md) |
| **CTE** | common table expression: a named query, `WITH name AS (...)`, usable in the statement that follows | [36](../modules/36-advanced-tsql/README.md) |
| **cursor (paging)** | the bookmark an API hands you to ask for the next page of a long list | [23](../modules/23-apis-webhooks/README.md) |

## D

| Term | Meaning | Explained in |
| --- | --- | --- |
| **Dapper** | a small library: you write the SQL, it sends the parameters and turns rows into objects | [21](../modules/21-sql-server/README.md) |
| **data annotations** | rule attributes on properties: `[Required]`, `[Range(1, 10)]` | [08](../modules/08-configuration-options/README.md) |
| **data reader** | a forward-only cursor over a query result, read one row at a time | [21](../modules/21-sql-server/README.md) |
| **daylight saving time (DST)** | moving the clocks one hour forward in spring and back in autumn | [31](../modules/31-time-clocks-units/README.md) |
| **`DbContext`** | your session with the database; holds the `DbSet`s and tracks changes | [10](../modules/10-efcore/README.md) |
| **`DBNull`** | how ADO.NET represents a database NULL; not the same as C# `null` | [21](../modules/21-sql-server/README.md) |
| **`DbSet<T>`** | "the table of T", the starting point of a query | [10](../modules/10-efcore/README.md) |
| **dead-letter queue** | where a queue puts messages it gave up on, with the reason, so they stop blocking the rest | [25](../modules/25-messaging-consistency/README.md) |
| **deadband** | the smallest change of a measured value that counts as a change | [28](../modules/28-realtime-devices/README.md) |
| **deadlock** | two parties each waiting for what the other holds | [16](../modules/16-concurrency-channels/README.md) |
| **deadlock** | threads waiting for each other in a circle; none can ever continue | [35](../modules/35-production-debugging/README.md) |
| **deadlock** | two sessions each waiting for a lock the other holds; one is chosen as victim | [37](../modules/37-sql-performance/README.md) |
| **decorator** | a wrapper with the same interface as the thing it wraps, adding something around it | [07](../modules/07-dependency-injection/README.md) |
| **deduplication** | recognising a repeated message or request and dropping it | [24](../modules/24-resilience-idempotency/README.md) |
| **defence in depth** | several independent layers of protection, so that one failure is not a disaster | [32](../modules/32-fail-safe-design/README.md) |
| **deferred** | the query is a recipe; it runs when you ask for results | [03](../modules/03-linq/README.md) |
| **delegate** | a type whose values are functions | [05](../modules/05-generics-delegates/README.md) |
| **`DelegatingHandler`** | a step in the outgoing pipeline that can change a request or response | [13](../modules/13-http-resilience/README.md) |
| **dependency** | another object a class needs in order to do its job | [07](../modules/07-dependency-injection/README.md) |
| **dependency injection** | giving a class its dependencies from outside, normally through the constructor | [07](../modules/07-dependency-injection/README.md) |
| **deployment** | putting a new version of the program into service | [20](../modules/20-deployment-containers/README.md) |
| **`Dictionary<K, V>`** | a lookup table: give it a key, get the value back, like a phone book | [01](../modules/01-syntax-refresh/README.md) |
| **dimension** | what a unit measures: mass, length, temperature | [31](../modules/31-time-clocks-units/README.md) |
| **distributed transaction** | one transaction over several servers, coordinated by MSDTC with two-phase commit | [38](../modules/38-across-databases/README.md) |
| **Dockerfile** | the recipe that builds an image | [20](../modules/20-deployment-containers/README.md) |
| **domain** | the business problem the software is about, and the code that models it | [18](../modules/18-architecture/README.md) |
| **domain event** | a record of something that happened: `WorkItemCompleted` | [18](../modules/18-architecture/README.md) |
| **DPAPI** | Windows data protection: encrypts data with a key that Windows keeps for one machine or one account | [29](../modules/29-windows-services-operations/README.md) |
| **drift** | a loop that slowly falls behind because each round adds its own run time | [30](../modules/30-control-concurrency/README.md) |
| **dual write** | changing two systems (database and broker) without one transaction around both: a crash in between leaves them disagreeing | [25](../modules/25-messaging-consistency/README.md) |
| **dump** | a file with the whole memory of a running process, threads and all; taking one pauses it for seconds | [35](../modules/35-production-debugging/README.md) |
| **durable execution** | running multi-step work so that it survives a restart, by storing its progress in a database | [26](../modules/26-state-machines-workflows/README.md) |
| **durable timer** | a wait stored as a time in a table ("not before 10:30") instead of a sleeping thread | [26](../modules/26-state-machines-workflows/README.md) |

## E

| Term | Meaning | Explained in |
| --- | --- | --- |
| **edge** | a computer close to the machines that collects their data and passes it on | [28](../modules/28-realtime-devices/README.md) |
| **endpoint** | one verb + path and the code that answers it | [09](../modules/09-minimal-apis-middleware/README.md) |
| **endpoint filter** | like middleware, but attached to specific endpoints | [09](../modules/09-minimal-apis-middleware/README.md) |
| **engineering units (EU)** | the real-world unit of a value: bar, °C, mm, kg | [31](../modules/31-time-clocks-units/README.md) |
| **entity** | a C# class that maps to a table | [10](../modules/10-efcore/README.md) |
| **enum** | a named set of constants, e.g. `Priority.High` | [02](../modules/02-types-records-nullability/README.md) |
| **environment variable** | a setting provided by the operating system or hosting platform | [08](../modules/08-configuration-options/README.md) |
| **environment variable** | a named setting the operating system hands to a process | [20](../modules/20-deployment-containers/README.md) |
| **escalation (promotion)** | `TransactionScope` turning a local transaction into a distributed one, for example when a second connection string joins | [38](../modules/38-across-databases/README.md) |
| **event** | a notification that something happened, which other code can subscribe to | [05](../modules/05-generics-delegates/README.md) |
| **eventual consistency** | copies of data may disagree for a short time, and are guaranteed to agree again once messages have arrived | [25](../modules/25-messaging-consistency/README.md) |
| **eventual consistency** | copies that disagree for a while after a change, and then agree | [38](../modules/38-across-databases/README.md) |
| **exactly-once** | the effect happens once: at-least-once delivery plus an idempotent receiver | [24](../modules/24-resilience-idempotency/README.md) |
| **exception** | an error object that is *thrown*; it stops the current work until some code *catches* it | [01](../modules/01-syntax-refresh/README.md) |
| **exception** | an object describing an error; throwing one stops normal flow | [06](../modules/06-exceptions-disposal/README.md) |
| **exception filter (`when`)** | an extra condition on a `catch`; if false, the catch is skipped | [06](../modules/06-exceptions-disposal/README.md) |
| **execution plan** | how SQL Server runs a query; *estimated* (before) or *actual* (after, with real counts) | [37](../modules/37-sql-performance/README.md) |
| **expand / migrate / contract** | changing a database in three releases: add the new, move to it, remove the old | [33](../modules/33-versioning-rollout/README.md) |
| **extract and override** | move a hard dependency (`DateTime.Now`, a database call) into a virtual method, then override it in a test subclass | [34](../modules/34-legacy-code/README.md) |

## F

| Term | Meaning | Explained in |
| --- | --- | --- |
| **`[Fact]` / `[Theory]`** | one test / one test run with several inputs | [11](../modules/11-testing/README.md) |
| **fail-safe** | when something fails, the system ends up in its safe state, not a random one | [32](../modules/32-fail-safe-design/README.md) |
| **fake** | a simple working stand-in for a real dependency | [11](../modules/11-testing/README.md) |
| **feature flag** | a setting that switches a feature on or off without a release | [33](../modules/33-versioning-rollout/README.md) |
| **field** | a variable that belongs to an object, usually private | [Start here](START-HERE.md) |
| **FIFO** | first in, first out: items leave in the order they arrived | [14](../modules/14-background-services/README.md) |
| **`finally`** | code that runs whether or not an exception happened | [06](../modules/06-exceptions-disposal/README.md) |
| **flags enum** | an enum where each member is one bit, so several can be combined in one value | [02](../modules/02-types-records-nullability/README.md) |
| **flaky test** | a test that sometimes passes and sometimes fails without a code change. Usually caused by real time, shared state or ordering | [11](../modules/11-testing/README.md) |
| **foreign key** | a column holding another table's id, e.g. `Order.CustomerId` | [10](../modules/10-efcore/README.md) |
| **forward compatible** | old code still works with data from newer senders (it ignores what it does not know) | [33](../modules/33-versioning-rollout/README.md) |
| **full jitter** | waiting a random time between zero and the backoff delay | [24](../modules/24-resilience-idempotency/README.md) |
| **`Func<...>` / `Action<...>`** | the ready-made delegate types: `Func` returns a value, `Action` does not | [05](../modules/05-generics-delegates/README.md) |
| **functional safety** | protecting people by a certified safety system (IEC 61508 and friends); not what this module does | [32](../modules/32-fail-safe-design/README.md) |

## G

| Term | Meaning | Explained in |
| --- | --- | --- |
| **GAC** | Global Assembly Cache: a machine-wide folder of shared libraries on .NET Framework | [22](../modules/22-dotnet-framework/README.md) |
| **gaps and islands** | the family of problems about runs of rows: periods of the same state, gaps in a sequence | [36](../modules/36-advanced-tsql/README.md) |
| **garbage collector (GC)** | the runtime part that frees unused heap objects | [15](../modules/15-performance/README.md) |
| **generic** | written with a type placeholder (`T`) that is filled in when used | [05](../modules/05-generics-delegates/README.md) |
| **gMSA** | group managed service account: a Windows account for services whose password Active Directory manages and rotates | [29](../modules/29-windows-services-operations/README.md) |
| **golden master** | everything the code produces for many inputs, saved; later runs are compared with it. Also *characterization test* or *approval test* | [34](../modules/34-legacy-code/README.md) |
| **graceful shutdown** | finishing or abandoning work cleanly when asked to stop | [14](../modules/14-background-services/README.md) |
| **graceful shutdown** | finishing current work before exiting | [20](../modules/20-deployment-containers/README.md) |
| **`GroupBy`** | sort items into buckets that share a key | [03](../modules/03-linq/README.md) |
| **guard** | a condition on a state transition: Complete is only allowed when all parts are produced | [26](../modules/26-state-machines-workflows/README.md) |
| **guard clause** | a check at the top of a method that rejects bad input early | [06](../modules/06-exceptions-disposal/README.md) |

## H

| Term | Meaning | Explained in |
| --- | --- | --- |
| **handler** | the class that carries out one kind of request | [18](../modules/18-architecture/README.md) |
| **hang** | the program is running but makes no progress, usually because threads wait for each other | [35](../modules/35-production-debugging/README.md) |
| **hard real time** | missing a deadline is a failure (a motion controller); needs a real-time OS or a PLC | [30](../modules/30-control-concurrency/README.md) |
| **hash** | a one-way fingerprint of data | [19](../modules/19-security-auth/README.md) |
| **hash chain** | each record includes a fingerprint of the one before, so an edit breaks the chain | [32](../modules/32-fail-safe-design/README.md) |
| **head blocker** | the one thread (or query) at the front of a queue of waiting ones | [35](../modules/35-production-debugging/README.md) |
| **health check** | code that reports whether the app or a dependency is working | [20](../modules/20-deployment-containers/README.md) |
| **heap / stack** | long-lived shared memory / short-lived per-method memory | [15](../modules/15-performance/README.md) |
| **heartbeat** | a regular 'I am alive' message | [28](../modules/28-realtime-devices/README.md) |
| **heartbeat, watchdog** | a signal that must keep changing, and the code that acts when it stops | [32](../modules/32-fail-safe-design/README.md) |
| **higher-order function** | a function that takes or returns another function | [05](../modules/05-generics-delegates/README.md) |
| **hint name** | the file name you give to a piece of generated code | [17](../modules/17-source-generators/README.md) |
| **HMAC** | a hash that also needs a secret key: a signature both sides can compute | [19](../modules/19-security-auth/README.md) |
| **host** | the application shell that starts, runs and stops your services | [14](../modules/14-background-services/README.md) |
| **hot path** | code that runs so often that its cost matters | [15](../modules/15-performance/README.md) |
| **HTTP** | the request/response protocol of the web | [09](../modules/09-minimal-apis-middleware/README.md) |
| **`HttpClient`** | the object that sends HTTP requests | [13](../modules/13-http-resilience/README.md) |
| **`HttpContext`** | the object holding everything about the current request and response | [09](../modules/09-minimal-apis-middleware/README.md) |
| **hub (SignalR)** | the server-side object that clients stay connected to and that pushes messages to them | [28](../modules/28-realtime-devices/README.md) |
| **hysteresis** | different limits to switch on and off, so a value near the limit does not flap | [35](../modules/35-production-debugging/README.md) |

## I

| Term | Meaning | Explained in |
| --- | --- | --- |
| **`IConfiguration`** | the merged, read-only view of all settings as text | [08](../modules/08-configuration-options/README.md) |
| **idempotency key** | a unique text the client sends with every attempt of one operation, so the server recognises a repeat | [23](../modules/23-apis-webhooks/README.md) |
| **idempotent** | doing it twice has the same effect as doing it once | [06](../modules/06-exceptions-disposal/README.md) |
| **idempotent** | safe to do twice: the second time changes nothing more | [13](../modules/13-http-resilience/README.md) |
| **`IDisposable` / `Dispose()`** | the standard "give it back now" method | [06](../modules/06-exceptions-disposal/README.md) |
| **`IHttpClientFactory`** | creates and recycles `HttpClient`s correctly; you get it through DI | [13](../modules/13-http-resilience/README.md) |
| **IIS** | Internet Information Services, the Windows web server that hosts .NET Framework web applications | [22](../modules/22-dotnet-framework/README.md) |
| **`ILogger<T>`** | the logger you inject; `T` names the class the lines come from | [12](../modules/12-logging-observability/README.md) |
| **immutable** | cannot be changed after it is created. To "change" it you make a new copy | [02](../modules/02-types-records-nullability/README.md) |
| **implicit conversion** | SQL Server converting one type to another to compare them; on the column side it prevents seeks | [37](../modules/37-sql-performance/README.md) |
| **incident** | a time when the system does not do its job for the people who depend on it | [35](../modules/35-production-debugging/README.md) |
| **`Include`** | "also load this related data in the same query" | [10](../modules/10-efcore/README.md) |
| **inbox** | a table of message ids already handled, written in the same transaction as the work, so a duplicate does nothing | [25](../modules/25-messaging-consistency/README.md) |
| **incremental generator** | a generator built as a pipeline that caches unchanged steps | [17](../modules/17-source-generators/README.md) |
| **index** | a lookup structure that makes searching a column fast. A **unique** index also forbids duplicates | [10](../modules/10-efcore/README.md) |
| **index** | a sorted structure over some columns that lets SQL Server find rows without reading the table | [37](../modules/37-sql-performance/README.md) |
| **inner exception** | the original error, kept inside a new, more meaningful one | [06](../modules/06-exceptions-disposal/README.md) |
| **instance** | one installed SQL Server; it holds many databases | [38](../modules/38-across-databases/README.md) |
| **interface** | a list of methods with no code: a promise about what something can do | [07](../modules/07-dependency-injection/README.md) |
| **invalid time** | a local time that never happens: the hour skipped in spring | [31](../modules/31-time-clocks-units/README.md) |
| **invalidation** | removing a cached answer at once because you know the real value changed | [27](../modules/27-batching-caching-loaders/README.md) |
| **invariant** | a rule that must always hold, e.g. "the balance is never negative" | [16](../modules/16-concurrency-channels/README.md) |
| **invariant** | a rule that must hold at all times | [18](../modules/18-architecture/README.md) |
| **isolation level** | how much a transaction is protected from others' changes, and how much it waits | [37](../modules/37-sql-performance/README.md) |
| **issuer / audience** | who created the token / which API it is meant for | [19](../modules/19-security-auth/README.md) |

## J

| Term | Meaning | Explained in |
| --- | --- | --- |
| **jitter** | a little randomness in the wait, so a thousand clients do not all retry at the same instant | [13](../modules/13-http-resilience/README.md) |
| **jitter** | how much the start of a round varies from its planned time | [30](../modules/30-control-concurrency/README.md) |
| **`Join`** | match items from two sequences that share a key, like looking up a name by id | [03](../modules/03-linq/README.md) |
| **JSON** | the text format for data: `{"id": 1, "title": "Buy milk", "done": false}` | [09](../modules/09-minimal-apis-middleware/README.md) |
| **Json.NET** | the `Newtonsoft.Json` library: the standard JSON library on .NET Framework | [23](../modules/23-apis-webhooks/README.md) |
| **JWT** | a signed token carrying claims | [19](../modules/19-security-auth/README.md) |

## K

| Term | Meaning | Explained in |
| --- | --- | --- |
| **key lookup** | for each row found in an index, a trip back to the table for the missing columns | [37](../modules/37-sql-performance/README.md) |
| **keyed service** | a registration with a name, so there can be several for one interface | [07](../modules/07-dependency-injection/README.md) |
| **keyset paging** | reading a table in pages by asking for the rows after the last key you saw, instead of skipping N rows | [27](../modules/27-batching-caching-loaders/README.md) |
| **kill switch** | a flag that switches a feature off everywhere at once | [33](../modules/33-versioning-rollout/README.md) |

## L

| Term | Meaning | Explained in |
| --- | --- | --- |
| **`LAG` / `LEAD`** | the value from the previous / next row of the partition | [36](../modules/36-advanced-tsql/README.md) |
| **lambda** | a small inline function: `x => x * 2` | [03](../modules/03-linq/README.md) |
| **lambda** | a function written inline: `x => x + 1` | [05](../modules/05-generics-delegates/README.md) |
| **last will** | an MQTT message the broker publishes for a device that disappeared without saying goodbye | [28](../modules/28-realtime-devices/README.md) |
| **leak** | memory that is kept although nothing needs it any more, so it only grows | [35](../modules/35-production-debugging/README.md) |
| **lease** | a claim on a row that expires by itself, so a worker that dies cannot block it for ever | [26](../modules/26-state-machines-workflows/README.md) |
| **left join** | like `Join`, but keeps the left item even when there is no match | [03](../modules/03-linq/README.md) |
| **legacy code** | code without tests (Feathers), whatever its age | [34](../modules/34-legacy-code/README.md) |
| **linked server** | a connection from one SQL Server to another, used with four-part names or `OPENQUERY` | [38](../modules/38-across-databases/README.md) |
| **liveness / readiness** | "restart me?" / "send me traffic?" | [20](../modules/20-deployment-containers/README.md) |
| **load balancer** | distributes incoming requests over the running copies | [20](../modules/20-deployment-containers/README.md) |
| **loader** | an object that collects single lookups and fetches them together in one round trip | [27](../modules/27-batching-caching-loaders/README.md) |
| **local time** | the time on the plant's clocks; differs from UTC by an offset that changes twice a year | [31](../modules/31-time-clocks-units/README.md) |
| **local transaction** | a transaction inside one instance, even across its databases; cheap | [38](../modules/38-across-databases/README.md) |
| **LocalDB** | a tiny SQL Server for developers on Windows that needs no setup | [21](../modules/21-sql-server/README.md) |
| **lock** | a session's claim on a row, page or table; others who need it incompatibly must wait | [37](../modules/37-sql-performance/README.md) |
| **lock escalation** | SQL Server replacing many row locks with one table lock, at about 5,000 locks | [37](../modules/37-sql-performance/README.md) |
| **lock ordering** | everybody takes several locks in the same agreed order, so a deadlock circle cannot form | [30](../modules/30-control-concurrency/README.md) |
| **log level** | how serious a line is: Information, Warning, Error, ... | [12](../modules/12-logging-observability/README.md) |
| **`[LoggerMessage]`** | an attribute that makes the compiler generate a fast logging method | [12](../modules/12-logging-observability/README.md) |
| **logical reads** | pages a query read (from memory or disk); the measure to compare | [37](../modules/37-sql-performance/README.md) |
| **LTS** | long-term support: a release that receives fixes for years | [Start here](START-HERE.md) |

## M

| Term | Meaning | Explained in |
| --- | --- | --- |
| **mailbox (queue, channel)** | where requests wait for the owner; many writers, one reader | [30](../modules/30-control-concurrency/README.md) |
| **materialize** | run the query and store the results: `ToList()`, `ToArray()`, `ToDictionary()` | [03](../modules/03-linq/README.md) |
| **mediator / dispatcher** | routes a request object to its handler | [18](../modules/18-architecture/README.md) |
| **message template** | text with `{Named}` holes; values are passed separately | [12](../modules/12-logging-observability/README.md) |
| **message version** | a number in every message that says which format it is in | [33](../modules/33-versioning-rollout/README.md) |
| **method** | a named block of code you can call, with inputs (parameters) and one output (return value) | [01](../modules/01-syntax-refresh/README.md) |
| **micro-batching** | collecting single items and sending them when the batch is full or its oldest item has waited long enough | [27](../modules/27-batching-caching-loaders/README.md) |
| **middleware** | a step every request passes through, before and after the endpoint | [09](../modules/09-minimal-apis-middleware/README.md) |
| **migration** | a versioned script that changes the database structure to match your classes | [10](../modules/10-efcore/README.md) |
| **mock** | a stand-in generated by a library that records calls. Useful, but fakes are usually clearer | [11](../modules/11-testing/README.md) |
| **Modbus** | a very simple, very widespread protocol for reading and writing numbered 16-bit values in a device | [28](../modules/28-realtime-devices/README.md) |
| **model binding** | ASP.NET Core filling your method's parameters from the route, query string, body and DI | [09](../modules/09-minimal-apis-middleware/README.md) |
| **monotonic clock** | a clock that only moves forward and is never adjusted: `Stopwatch` | [31](../modules/31-time-clocks-units/README.md) |
| **MQTT** | a light publish/subscribe protocol: devices publish to topics on a broker | [28](../modules/28-realtime-devices/README.md) |
| **MSDTC** | Microsoft Distributed Transaction Coordinator, the Windows service that runs distributed transactions | [38](../modules/38-across-databases/README.md) |
| **mutant** | a deliberately broken copy of the code. Good tests "kill" it, meaning at least one test fails | [11](../modules/11-testing/README.md) |
| **mutex** | "mutual exclusion": a lock | [16](../modules/16-concurrency-channels/README.md) |

## N

| Term | Meaning | Explained in |
| --- | --- | --- |
| **N+1 problem** | 1 query for a list, then 1 more per item. The classic ORM performance bug | [10](../modules/10-efcore/README.md) |
| **N+1 queries** | one query for a list, then one more query for each of its N items; the most common performance bug | [27](../modules/27-batching-caching-loaders/README.md) |
| **named options** | several instances of one options class, told apart by name | [08](../modules/08-configuration-options/README.md) |
| **namespace** | a name prefix that groups related types, like a folder for code | [Start here](START-HERE.md) |
| **Native AOT** | compiling to machine code ahead of time: fast start, small image, some limitations | [20](../modules/20-deployment-containers/README.md) |
| **natural key** | an identifier the thing already has in the real world, such as order number plus line | [24](../modules/24-resilience-idempotency/README.md) |
| **navigation property** | a property that points at related entities, e.g. `customer.Orders` | [10](../modules/10-efcore/README.md) |
| **.NET** | the platform and standard library that run C# programs | [Start here](START-HERE.md) |
| **.NET Framework** | the original, Windows-only .NET (last version 4.8.1); also called full framework | [22](../modules/22-dotnet-framework/README.md) |
| **.NET Standard** | a list of APIs that both .NET Framework and modern .NET provide; a library built for it runs on both | [22](../modules/22-dotnet-framework/README.md) |
| **`netstandard2.0`** | the older target a generator project must use so every compiler host can load it | [17](../modules/17-source-generators/README.md) |
| **nonclustered index** | a separate sorted copy of some columns, pointing back to the table | [37](../modules/37-sql-performance/README.md) |
| **NuGet** | the package system for .NET libraries | [Start here](START-HERE.md) |
| **`null`** | "no value here". Using it as if it were a value crashes, so C# makes you check | [01](../modules/01-syntax-refresh/README.md) |
| **nullable (`T?`)** | "a `T`, or nothing". The compiler makes you handle the "nothing" case | [02](../modules/02-types-records-nullability/README.md) |

## O

| Term | Meaning | Explained in |
| --- | --- | --- |
| **O(1)** | "constant time": takes the same time whether there are 10 items or 10 million | [05](../modules/05-generics-delegates/README.md) |
| **object / instance** | one concrete thing made from a class with `new` | [Start here](START-HERE.md) |
| **offset** | the difference between a local time and UTC at one instant, e.g. −05:00 for Chicago in summer | [31](../modules/31-time-clocks-units/README.md) |
| **on-premises** | running on the company's own servers instead of a cloud provider's | [29](../modules/29-windows-services-operations/README.md) |
| **OPC UA** | a rich industrial protocol with named, typed values, subscriptions and security | [28](../modules/28-realtime-devices/README.md) |
| **open generic** | a registration for `IRepository<>` that works for every `T` | [07](../modules/07-dependency-injection/README.md) |
| **optimistic concurrency** | "assume nobody else edits this row, but check when saving" | [10](../modules/10-efcore/README.md) |
| **options class** | a plain class whose properties are the settings for one feature | [08](../modules/08-configuration-options/README.md) |
| **orchestrator** | software that runs and supervises containers, e.g. Kubernetes | [20](../modules/20-deployment-containers/README.md) |
| **`OrderBy` / `ThenBy`** | sort, and break ties | [03](../modules/03-linq/README.md) |
| **outbox** | a table of messages to send, written in the same transaction as the business change and published later by a relay | [25](../modules/25-messaging-consistency/README.md) |
| **`OVER (...)`** | the part that defines the window: `PARTITION BY` (which rows belong together) and `ORDER BY` (in which order) | [36](../modules/36-advanced-tsql/README.md) |
| **overrun** | a round that is still running when the next one is due | [30](../modules/30-control-concurrency/README.md) |
| **owner (actor)** | the one loop that is allowed to use a resource; everybody else sends it messages | [30](../modules/30-control-concurrency/README.md) |

## P

| Term | Meaning | Explained in |
| --- | --- | --- |
| **page** | the 8 KB unit in which SQL Server stores and reads data | [37](../modules/37-sql-performance/README.md) |
| **paging** | returning a long list in pieces, one request per piece | [23](../modules/23-apis-webhooks/README.md) |
| **parallel run (shadow)** | send each request to old and new, use the old answer, and compare | [34](../modules/34-legacy-code/README.md) |
| **parameter (SQL)** | a named placeholder in SQL (`@id`) whose value is sent separately, as data | [21](../modules/21-sql-server/README.md) |
| **`partial`** | a class or method whose parts can live in several files, some of them generated | [17](../modules/17-source-generators/README.md) |
| **partition** | in a window: the rows that belong together, such as all readings of one machine | [36](../modules/36-advanced-tsql/README.md) |
| **pattern** | a shape to test a value against: a type, a comparison, a property, a list layout | [02](../modules/02-types-records-nullability/README.md) |
| **PBKDF2** | a slow, password-grade hash function built into .NET | [19](../modules/19-security-auth/README.md) |
| **percentile (p50, p99)** | the value below which 50 % (or 99 %) of the measurements fall | [35](../modules/35-production-debugging/README.md) |
| **`PeriodicTimer`** | "wake me every N seconds" as something you `await` | [14](../modules/14-background-services/README.md) |
| **permanent failure** | a failure that will be the same next time, so retrying is pointless | [24](../modules/24-resilience-idempotency/README.md) |
| **pipeline** | the ordered chain of middleware | [09](../modules/09-minimal-apis-middleware/README.md) |
| **pipeline behavior** | a step wrapped around every handler | [18](../modules/18-architecture/README.md) |
| **PLC** | programmable logic controller: the industrial computer that runs a machine | [28](../modules/28-realtime-devices/README.md) |
| **poison message** | a message that fails every time it is processed; it must be set aside or it blocks the queue | [25](../modules/25-messaging-consistency/README.md) |
| **policy** | a named authorization rule, e.g. `AdminOnly` | [19](../modules/19-security-auth/README.md) |
| **poller** | a background job that asks a table every few seconds which rows are due | [26](../modules/26-state-machines-workflows/README.md) |
| **polling** | asking again and again whether something changed, as opposed to being told | [23](../modules/23-apis-webhooks/README.md) |
| **Polly** | the library behind `Microsoft.Extensions.Http.Resilience` | [13](../modules/13-http-resilience/README.md) |
| **polyfill** | a small piece of code that adds a missing newer feature to an older platform | [22](../modules/22-dotnet-framework/README.md) |
| **port / adapter** | an interface the core needs / a class that fulfils it with real technology | [18](../modules/18-architecture/README.md) |
| **postmortem / incident review** | the written account afterwards: timeline, cause, what changes. Blameless: about the system, not a person | [35](../modules/35-production-debugging/README.md) |
| **primary key** | the column that uniquely identifies a row, usually `Id` | [10](../modules/10-efcore/README.md) |
| **problem details** | the standard JSON shape for an error response (RFC 9457) | [09](../modules/09-minimal-apis-middleware/README.md) |
| **project** | a folder with a `.csproj` file: one buildable unit | [Start here](START-HERE.md) |
| **projection** | selecting only the fields you need with `Select`, instead of whole entities | [10](../modules/10-efcore/README.md) |
| **property** | a named value on an object, like `item.Quantity`. It can be read-only from outside | [01](../modules/01-syntax-refresh/README.md) |

## Q

| Term | Meaning | Explained in |
| --- | --- | --- |
| **quality** | how far a value can be trusted: Good, Uncertain or Bad | [31](../modules/31-time-clocks-units/README.md) |
| **Query Store** | a built-in record of every query's plans and run times, kept in the database | [37](../modules/37-sql-performance/README.md) |

## R

| Term | Meaning | Explained in |
| --- | --- | --- |
| **race condition** | a bug whose appearance depends on timing | [16](../modules/16-concurrency-channels/README.md) |
| **rate-of-change limit** | the largest change one entry may make, so a typo cannot jump a value | [32](../modules/32-fail-safe-design/README.md) |
| **raw counts** | the integer an analog input card reports, before it is turned into units | [31](../modules/31-time-clocks-units/README.md) |
| **raw SQL** | SQL you write yourself and hand to EF Core instead of LINQ | [21](../modules/21-sql-server/README.md) |
| **read your own writes** | the guarantee that a user sees their own change right after making it | [38](../modules/38-across-databases/README.md) |
| **read-back (write verification)** | reading a value after writing it, to see what the machine really holds | [32](../modules/32-fail-safe-design/README.md) |
| **readable secondary** | a copy of the database on another server (availability group) that accepts reads, a little behind | [38](../modules/38-across-databases/README.md) |
| **`ReadOnlySpan<T>`** | the same, but read-only. A `string` converts to `ReadOnlySpan<char>` for free | [15](../modules/15-performance/README.md) |
| **reconciliation** | a scheduled job that compares two systems and repairs or reports the differences that messaging missed | [25](../modules/25-messaging-consistency/README.md) |
| **reconciliation** | comparing two systems' data to find and fix the differences | [38](../modules/38-across-databases/README.md) |
| **record** | a type for data; equality compares the values inside | [02](../modules/02-types-records-nullability/README.md) |
| **recursive CTE** | a CTE that refers to itself, used to walk trees and chains | [36](../modules/36-advanced-tsql/README.md) |
| **redact** | to remove the secret parts of a text before it is logged or shown | [29](../modules/29-windows-services-operations/README.md) |
| **reflection** | inspecting types while the program runs: flexible, slow | [17](../modules/17-source-generators/README.md) |
| **register** | tell the container "for this type, use that class, with this lifetime" | [07](../modules/07-dependency-injection/README.md) |
| **register (Modbus)** | one numbered 16-bit value in a Modbus device | [28](../modules/28-realtime-devices/README.md) |
| **reload** | picking up a changed settings file while the app is running | [08](../modules/08-configuration-options/README.md) |
| **replay attack** | sending a recorded, genuine message a second time; a signed timestamp stops it | [23](../modules/23-apis-webhooks/README.md) |
| **report by exception** | sending a value only when it changed by the deadband or more, or after a maximum silence | [28](../modules/28-realtime-devices/README.md) |
| **repository** | a port for storing and finding aggregates | [18](../modules/18-architecture/README.md) |
| **resolve** | ask the container for an object | [07](../modules/07-dependency-injection/README.md) |
| **resource** | something limited that must be given back: file handle, connection, lock | [06](../modules/06-exceptions-disposal/README.md) |
| **resource-based authorization** | a rule that depends on the object itself: "is this *your* document?" | [19](../modules/19-security-auth/README.md) |
| **Result** | a return value that is either a success with a value or a failure with a reason | [06](../modules/06-exceptions-disposal/README.md) |
| **retained message** | the last message of an MQTT topic, kept by the broker and given to every new subscriber at once | [28](../modules/28-realtime-devices/README.md) |
| **retry / backoff** | trying again / waiting longer between attempts | [13](../modules/13-http-resilience/README.md) |
| **retry storm** | many clients or layers retrying at once and keeping a struggling system down | [24](../modules/24-resilience-idempotency/README.md) |
| **ring (canary) rollout** | turning something on for a small group first, then larger ones | [33](../modules/33-versioning-rollout/README.md) |
| **rollback** | going back to the previous version | [33](../modules/33-versioning-rollout/README.md) |
| **rollover** | a counter going from its maximum back to 0, like a car's odometer | [31](../modules/31-time-clocks-units/README.md) |
| **Roslyn** | the C# compiler, usable as a library | [17](../modules/17-source-generators/README.md) |
| **round trip** | one request to another system and its answer; the unit that usually costs the time | [27](../modules/27-batching-caching-loaders/README.md) |
| **route** | the path pattern, e.g. `/todos/{id:int}`. `{id:int}` captures a number from the URL | [09](../modules/09-minimal-apis-middleware/README.md) |
| **route group** | several endpoints sharing a path prefix and settings | [09](../modules/09-minimal-apis-middleware/README.md) |
| **`ROW_NUMBER()`** | numbers the rows of each partition 1, 2, 3, in the window's order | [36](../modules/36-advanced-tsql/README.md) |
| **running total** | a sum of everything up to and including this row: `SUM(...) OVER (ORDER BY ...)` | [36](../modules/36-advanced-tsql/README.md) |
| **runtime** | the engine that executes the compiled program; also "at run time" = while the program runs | [Start here](START-HERE.md) |

## S

| Term | Meaning | Explained in |
| --- | --- | --- |
| **safe state** | the state a machine should be left in when control is lost; decided per machine | [32](../modules/32-fail-safe-design/README.md) |
| **saga** | a business process across several systems, done as steps that each have an undo instead of one big transaction | [25](../modules/25-messaging-consistency/README.md) |
| **salt** | random data mixed in before hashing | [19](../modules/19-security-auth/README.md) |
| **sargable** | a condition an index can be used for: the column stands alone, not inside a function | [37](../modules/37-sql-performance/README.md) |
| **scan / period** | one round of a timing loop / the time between the starts of two rounds | [30](../modules/30-control-concurrency/README.md) |
| **scope** | extra fields attached to every log line written inside a block | [12](../modules/12-logging-observability/README.md) |
| **scope** | a short-lived DI container for one unit of work | [14](../modules/14-background-services/README.md) |
| **scoped** | one object per scope. In a web app, a scope is one HTTP request | [07](../modules/07-dependency-injection/README.md) |
| **SDK** | the installed toolkit containing the compiler and the `dotnet` command | [Start here](START-HERE.md) |
| **seam** | a place where you can change what code does without editing it there, for example a virtual method a test can override | [34](../modules/34-legacy-code/README.md) |
| **secret** | a setting that must not be in the repository: passwords, API keys | [08](../modules/08-configuration-options/README.md) |
| **section** | a branch of the settings tree, e.g. everything under `Smtp` | [08](../modules/08-configuration-options/README.md) |
| **seek / scan** | jump straight to the wanted rows / read everything from start to end | [37](../modules/37-sql-performance/README.md) |
| **`Select`** | turn each item into something else (map) | [03](../modules/03-linq/README.md) |
| **select before operate (SBO)** | a two-step command: select a device, then operate it within a time limit | [32](../modules/32-fail-safe-design/README.md) |
| **`SelectMany`** | each item contains a list; join all those lists into one flat sequence | [03](../modules/03-linq/README.md) |
| **semantic versioning** | MAJOR.MINOR.PATCH: breaking, additive, fix | [33](../modules/33-versioning-rollout/README.md) |
| **semaphore** | a counter that lets only N things through at once | [04](../modules/04-async-await/README.md) |
| **semaphore** | a lock with N permits instead of one | [16](../modules/16-concurrency-channels/README.md) |
| **sequence / `IEnumerable<T>`** | anything you can loop over, one item at a time | [03](../modules/03-linq/README.md) |
| **sequence number** | a counter the sender attaches to its messages so the receiver can tell new from old | [24](../modules/24-resilience-idempotency/README.md) |
| **service account** | the Windows identity a service runs as; it decides what the service may touch | [29](../modules/29-windows-services-operations/README.md) |
| **Service Control Manager (SCM)** | the part of Windows that starts, stops and watches services | [29](../modules/29-windows-services-operations/README.md) |
| **set-based** | one statement that works on all the rows at once; the opposite of a loop that handles one row per round trip | [36](../modules/36-advanced-tsql/README.md) |
| **setpoint** | the target value you send to a controller: a temperature, a speed, a pressure | [32](../modules/32-fail-safe-design/README.md) |
| **shared state** | data that more than one thread can reach | [16](../modules/16-concurrency-channels/README.md) |
| **SignalR** | the .NET library for pushing messages from a server to connected browsers and programs | [28](../modules/28-realtime-devices/README.md) |
| **SIGTERM** | the "please stop" signal the platform sends before it kills a process | [20](../modules/20-deployment-containers/README.md) |
| **SIMD / vectorised** | CPU instructions that process many values at once | [15](../modules/15-performance/README.md) |
| **singleton** | one shared object for the whole application | [07](../modules/07-dependency-injection/README.md) |
| **slice** | a smaller window into the same memory: `span[2..5]` | [15](../modules/15-performance/README.md) |
| **snapshot** | a frozen copy of values that nobody changes after it is built, so anyone can read it without a lock | [30](../modules/30-control-concurrency/README.md) |
| **snapshot isolation** | reading the last committed version of rows, from a version store, without waiting | [37](../modules/37-sql-performance/README.md) |
| **soft real time** | missing a deadline now and then is tolerated, if it is noticed (a PC that polls a PLC) | [30](../modules/30-control-concurrency/README.md) |
| **solution** | a list of projects that belong together | [Start here](START-HERE.md) |
| **source generator** | code that runs in the compiler and adds source files to your project | [17](../modules/17-source-generators/README.md) |
| **span** | one step of a trace, inside one program | [29](../modules/29-windows-services-operations/README.md) |
| **span / `Activity`** | one timed step inside a trace | [12](../modules/12-logging-observability/README.md) |
| **`Span<T>`** | a window onto a run of memory; cannot be stored in fields or used across `await` | [15](../modules/15-performance/README.md) |
| **sprout** | write the new feature as new, separate, tested code, and call it from the old code in one line | [34](../modules/34-legacy-code/README.md) |
| **SQL injection** | an attack where text from a user ends up being run as SQL; prevented by parameters | [21](../modules/21-sql-server/README.md) |
| **stack trace** | the list of method calls that led to the error. Your best debugging clue | [06](../modules/06-exceptions-disposal/README.md) |
| **`stackalloc`** | reserve a small buffer on the stack | [15](../modules/15-performance/README.md) |
| **`static`** | belongs to the class itself, not to one object. You call it as `Basics.FizzBuzz(3)` | [01](../modules/01-syntax-refresh/README.md) |
| **stale** | said of a cached value that is older than you would like | [27](../modules/27-batching-caching-loaders/README.md) |
| **stampede** | many callers loading the same missing cache entry at the same moment | [27](../modules/27-batching-caching-loaders/README.md) |
| **state machine** | a closed list of states plus the allowed moves between them, kept in one place | [26](../modules/26-state-machines-workflows/README.md) |
| **static abstract member** | an interface can require a *static* method, so generic code can call `T.Parse(...)` | [05](../modules/05-generics-delegates/README.md) |
| **status code** | the three-digit result: 200 ok, 404 not found, 500 server error | [13](../modules/13-http-resilience/README.md) |
| **stopping token** | a `CancellationToken` that is cancelled when the app shuts down | [14](../modules/14-background-services/README.md) |
| **store and forward** | keep data locally first, send it when the link allows, delete it after the receiver confirmed | [28](../modules/28-realtime-devices/README.md) |
| **stored procedure** | a named piece of SQL saved in the database and called like a function | [21](../modules/21-sql-server/README.md) |
| **strangler fig** | put a router in front; move operations from old to new one by one until the old system gets nothing | [34](../modules/34-legacy-code/README.md) |
| **strong consistency** | every reader sees every committed write immediately | [38](../modules/38-across-databases/README.md) |
| **structured logging** | logs stored as fields you can query, not just text | [12](../modules/12-logging-observability/README.md) |
| **subscribe / publish** | register interest in an event / announce that it happened | [05](../modules/05-generics-delegates/README.md) |
| **supervisor** | code that starts loops, restarts one that crashes, and stops them all | [30](../modules/30-control-concurrency/README.md) |
| **switch expression** | picks one result by trying patterns from top to bottom | [02](../modules/02-types-records-nullability/README.md) |
| **symbol** | what a name means: a type, a method, a field | [17](../modules/17-source-generators/README.md) |
| **synchronization context** | an object that decides on which thread the code after an `await` continues | [22](../modules/22-dotnet-framework/README.md) |
| **synchronous** | do one thing, wait until it is finished, then do the next | [04](../modules/04-async-await/README.md) |
| **synonym** | a local name (`dbo.ErpStock`) for an object somewhere else; the SQL stays the same in every environment | [38](../modules/38-across-databases/README.md) |
| **syntax tree / syntax node** | your code's text as a tree / one piece of it | [17](../modules/17-source-generators/README.md) |
| **system of record** | the one system that owns a piece of data; every other copy follows it | [25](../modules/25-messaging-consistency/README.md) |

## T

| Term | Meaning | Explained in |
| --- | --- | --- |
| **T-SQL** | SQL Server's own dialect of SQL | [21](../modules/21-sql-server/README.md) |
| **table / row / column** | spreadsheet / one line in it / one field | [10](../modules/10-efcore/README.md) |
| **table-valued parameter (TVP)** | a parameter that is a whole table, of a type created with `CREATE TYPE ... AS TABLE` | [36](../modules/36-advanced-tsql/README.md) |
| **tag** | a label on a measurement, like `status=ok` | [12](../modules/12-logging-observability/README.md) |
| **target framework** | the runtime a project is compiled for, such as `net48` or `net10.0` | [22](../modules/22-dotnet-framework/README.md) |
| **`Task` / `Task<T>`** | a receipt for work in progress; `Task<T>` will carry a result of type `T` | [04](../modules/04-async-await/README.md) |
| **`Task.WhenAll`** | a task that finishes when **all** the given tasks have finished | [04](../modules/04-async-await/README.md) |
| **`Task.WhenAny`** | a task that finishes when **the first** of the given tasks finishes | [04](../modules/04-async-await/README.md) |
| **temporal table** | a table for which SQL Server keeps the history of every row automatically | [36](../modules/36-advanced-tsql/README.md) |
| **test** | code that runs other code and checks the result | [11](../modules/11-testing/README.md) |
| **thread** | a worker inside the process that executes code. Threads are limited, so do not make them wait idly | [04](../modules/04-async-await/README.md) |
| **thread** | one independent line of execution; a process has many | [16](../modules/16-concurrency-channels/README.md) |
| **thread** | one line of execution; a process has many, and they run at the same time on different cores | [30](../modules/30-control-concurrency/README.md) |
| **thread pool** | a shared set of threads that .NET uses for tasks, timers and `await` continuations | [30](../modules/30-control-concurrency/README.md) |
| **thread-safe** | correct even when called from many threads at once | [16](../modules/16-concurrency-channels/README.md) |
| **three-part name** | `database.schema.table`: a table in another database of the same instance | [38](../modules/38-across-databases/README.md) |
| **`throw`** | raise an exception | [06](../modules/06-exceptions-disposal/README.md) |
| **time synchronization (NTP, PTP)** | setting computers' clocks from a time server; NTP to milliseconds, PTP (IEEE 1588) to microseconds | [31](../modules/31-time-clocks-units/README.md) |
| **time to live (TTL)** | how long a cached answer may be used before it must be loaded again | [27](../modules/27-batching-caching-loaders/README.md) |
| **time to live (TTL)** | how long a command stays meaningful; after that it is dropped | [32](../modules/32-fail-safe-design/README.md) |
| **time zone** | a place's rules for its offset over the years, e.g. `America/Chicago`; not the same as an offset | [31](../modules/31-time-clocks-units/README.md) |
| **time-series** | measurements stored as tag, time and value; many rows, rarely updated | [28](../modules/28-realtime-devices/README.md) |
| **timeout** | a limit on how long you are willing to wait | [04](../modules/04-async-await/README.md) |
| **`TimeProvider`** | the built-in .NET abstraction for "what time is it?". `FakeTimeProvider` lets a test set and advance the clock | [11](../modules/11-testing/README.md) |
| **tolerant reader** | a reader that takes only what it needs and ignores (and keeps) the rest | [33](../modules/33-versioning-rollout/README.md) |
| **topic (MQTT)** | the name a message is published under, written like a path | [28](../modules/28-realtime-devices/README.md) |
| **trace** | the whole journey of one request through several programs | [29](../modules/29-windows-services-operations/README.md) |
| **trace id** | the id that all log lines and spans of one trace share | [29](../modules/29-windows-services-operations/README.md) |
| **traceparent** | the W3C HTTP header that carries trace id, span id and flags from one program to the next | [29](../modules/29-windows-services-operations/README.md) |
| **transient** | a new object every time one is requested | [07](../modules/07-dependency-injection/README.md) |
| **transient fault** | a failure that goes away by itself: a blip, a restart | [13](../modules/13-http-resilience/README.md) |
| **`try` / `catch`** | "try this; if a matching exception is thrown, run this instead" | [06](../modules/06-exceptions-disposal/README.md) |
| **transition** | one allowed move of a state machine: in state A, trigger T leads to state B | [26](../modules/26-state-machines-workflows/README.md) |
| **trigger** | something that happens to a thing with a state machine and may move it to another state | [26](../modules/26-state-machines-workflows/README.md) |
| **tuple** | a few values travelling together: `(3, -4)` | [01](../modules/01-syntax-refresh/README.md) |
| **twelve-factor app** | a well-known checklist for cloud-friendly apps; "config in the environment" is one factor | [20](../modules/20-deployment-containers/README.md) |
| **type** | what kind of value something is: `int`, `string`, `bool`, `List<int>` | [01](../modules/01-syntax-refresh/README.md) |
| **type parameter** | the placeholder itself: the `T` in `List<T>` | [05](../modules/05-generics-delegates/README.md) |
| **typed client** | your own class (e.g. `WeatherClient`) that wraps an `HttpClient` and offers meaningful methods | [13](../modules/13-http-resilience/README.md) |
| **`TypedResults`** | helpers that build responses: `TypedResults.Ok(x)`, `.NotFound()`, `.Created(...)` | [09](../modules/09-minimal-apis-middleware/README.md) |

## U

| Term | Meaning | Explained in |
| --- | --- | --- |
| **UI thread** | the one thread that may change a WinForms or WPF window | [30](../modules/30-control-concurrency/README.md) |
| **unit test** | a small automated check of one piece of code | [Start here](START-HERE.md) |
| **upgrade chain** | small steps that each lift a message one version up: v1 to v2, v2 to v3 | [33](../modules/33-versioning-rollout/README.md) |
| **upsert** | insert the row, or update it if it already exists | [24](../modules/24-resilience-idempotency/README.md) |
| **upsert** | update the row if it exists, insert it if it does not | [36](../modules/36-advanced-tsql/README.md) |
| **`using`** | calls `Dispose()` for you at the end of the block | [06](../modules/06-exceptions-disposal/README.md) |
| **UTC** | Coordinated Universal Time; the one time scale with no daylight saving, used for storing and exchanging times | [31](../modules/31-time-clocks-units/README.md) |

## V

| Term | Meaning | Explained in |
| --- | --- | --- |
| **validation** | checking the bound values against rules | [08](../modules/08-configuration-options/README.md) |
| **value type / reference type** | a value type (`int`, `struct`) is copied when assigned; a reference type (`class`) is shared, both variables point at the same object | [02](../modules/02-types-records-nullability/README.md) |
| **variable** | a named place that holds a value: `var count = 3;` | [01](../modules/01-syntax-refresh/README.md) |
| **vertical slice** | all the code of one use case, kept together | [18](../modules/18-architecture/README.md) |

## W

| Term | Meaning | Explained in |
| --- | --- | --- |
| **wall clock** | the settable clock: `DateTimeOffset.UtcNow`, `DateTime.Now` | [31](../modules/31-time-clocks-units/README.md) |
| **Web API 2** | the .NET Framework library for building HTTP APIs (`ApiController`) | [23](../modules/23-apis-webhooks/README.md) |
| **`web.config`** | the XML configuration file of a .NET Framework web application | [22](../modules/22-dotnet-framework/README.md) |
| **`WebApplicationFactory`** | starts your whole ASP.NET Core app inside the test process | [11](../modules/11-testing/README.md) |
| **webhook** | an HTTP call another system makes to *you* when something happens | [19](../modules/19-security-auth/README.md) |
| **webhook signature** | an HMAC of timestamp and body in a header, proving who sent a webhook | [23](../modules/23-apis-webhooks/README.md) |
| **`Where`** | keep only the items that pass a test (filter) | [03](../modules/03-linq/README.md) |
| **window function** | a function that computes a value for each row from a set of related rows (its window), without merging them | [36](../modules/36-advanced-tsql/README.md) |
| **`with`** | makes a copy of a record with a few fields replaced | [02](../modules/02-types-records-nullability/README.md) |
| **Windows service** | a program that Windows starts at boot and runs in the background without a logged-in user | [29](../modules/29-windows-services-operations/README.md) |
| **workflow** | a fixed list of steps that belong together and may take minutes or days to finish | [26](../modules/26-state-machines-workflows/README.md) |
| **wrap** | call the old code from new code that adds something before or after it | [34](../modules/34-legacy-code/README.md) |
