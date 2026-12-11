from lib import *


class S29E1(Sol):
    title = "29 · Solution 1 · WorkerLoop.RunAsync"
    goal = "Traced over three rounds: a good one, one where the database is down, and one that is stopped"
    module, anchor = "29", "public static async Task RunAsync"
    steps = [
        ("while (!stop.IsCancellationRequested)", "Has anybody asked us to stop?", "no: round 1"),
        ("await work(stop)", "Do the work. The token is handed in, so the work can stop early too.", "3 orders moved"),
        ("await delay(interval, stop)", "Then wait. In production this is Task.Delay.", "5 seconds"),
        ("await work(stop)", "Round 2. The database is restarting.", "throws SqlException"),
        ("catch (OperationCanceledException) when", "Is it a cancellation, AND were we asked to stop?", "no: not this catch"),
        ("catch (Exception error)", "Then it is an ordinary failure of one round.", ""),
        ("onError(error)", "Report it. Nothing else. The loop is still alive.", "logged"),
        ("await delay(interval, stop)", "And wait as usual, so that a dead database is not hammered.", "5 seconds"),
        ("await delay(interval, stop)", "Round 3 works. During its wait, Windows asks the service to stop.", "throws\nOperationCanceledException"),
        ("catch (OperationCanceledException)@2", "Caught.", ""),
        ("break;@2", "Leave the loop. The method ends normally, and its task completes.", "stopped cleanly"),
    ]
    why = [
        "Two separate `try` blocks, because the two awaits fail in different ways and need different reactions. The work may fail for a hundred reasons and the loop must survive them. The wait only ever 'fails' by being cancelled, and that means stop.",
        "The filter `when (stop.IsCancellationRequested)` separates two things that look the same. A timeout inside the work (module 24) also throws `OperationCanceledException`. Without the filter, one slow call would end the service silently. With it, only a cancellation that *we* asked for leaves the loop; any other one is reported like every other error.",
        "The wait is outside the first `try`, so it runs after a failed round too. A dependency that is down gets one attempt per interval, not thousands per second.",
        "`onError` is a parameter. The loop does not know whether errors go to a file, the Event Log or a test's list, and it should not.",
        "`delay` is a parameter as well. Production passes `Task.Delay`; the tests pass a fake that returns at once, which is how a test can run a hundred rounds in a millisecond.",
        "The next round starts only after `await work(stop)` has returned. Two rounds cannot overlap, which a periodic timer cannot promise.",
        "The method returns normally on a stop. The caller can then treat *any* exception from this task as a real fault.",
        "If `onError` itself throws, the loop ends. Keep that callback trivial.",
    ]


class S29E2a(Sol):
    title = "29 · Solution 2a · ServiceRunner.Start"
    goal = "Traced with Windows calling OnStart on a freshly created service"
    module, anchor = "29", "public void Start"
    steps = [
        ("_running != null", "Was it started before?", "null: no"),
        ("new CancellationTokenSource()", "The switch that will later say 'stop'. Kept in a field.", ""),
        ("var token = _stopSource.Token", "The receiving end of that switch, for the work.", ""),
        ("Task.Run(() => _run(token))", "Start the work on a thread-pool thread. Keep the task. Do NOT wait for it.", "_running = a running task"),
    ]
    why = [
        "`Start` is called from `OnStart`, and Windows waits for `OnStart` to return, by default about 30 seconds. So the method must only *begin* the work.",
        "`Task.Run` and not a direct call `_run(token)`. An async method runs on the caller's thread until its first real `await`. If the work opens a connection or reads a file before that, a direct call would make `Start` wait for it. `Task.Run` moves all of it off the caller's thread, whatever the work does first.",
        "The task is stored, not awaited and not thrown away. It is the only handle to the work: `StopAsync` needs it to know when the work has ended, and to see whether it failed.",
        "The token is copied into a local variable before the lambda. The lambda then captures that value, not the field, which could be replaced later.",
        "A second `Start` throws. Two loops over the same data are exactly the overlap this design avoids.",
    ]


class S29E2b(Sol):
    title = "29 · Solution 2b · ServiceRunner.StopAsync"
    goal = "Traced with a running loop and a timeout of 20 seconds"
    module, anchor = "29", "public async Task<bool> StopAsync"
    steps = [
        ("_running == null", "Stop without start: nothing to do.", "running: go on"),
        ("_stopSource.Cancel()", "Flip the switch. The loop sees it in its wait, or after its current round.", "stop requested"),
        ("Task.WhenAny(_running, Task.Delay(timeout))", "Wait for whichever comes first: the end of the work, or 20 seconds.", "the work ended\nafter 0.3 s"),
        ("first != _running", "Did the timeout win?", "no"),
        ("await _running", "Await the finished task, so that an exception it holds is seen, here.", "no exception"),
        ("return true", "A clean stop.", "true"),
        ("if (first != _running) return false", "The other ending: the work is stuck in a call that ignores the token.", "after 20 s:\nreturn false"),
    ]
    why = [
        "Cancel, then wait. Cancelling only *asks*. The work may be in the middle of writing a row, and the process must not exit until it has finished or the limit is reached.",
        "`Task.WhenAny` with a `Task.Delay` is a wait with a limit (module 24). It never throws because of the work; it only tells you which task finished first.",
        "Returning `false` instead of waiting for ever is honest. The shell logs it, Windows ends the process, and whatever was cut off is repeated after the restart. That is safe if the work is built for it (modules 24 and 26).",
        "The final `await _running` is in a `try`/`catch`. A task that failed keeps its exception until somebody awaits it. Awaiting here observes it; catching it keeps 'the work ended badly' from turning into 'Stop crashed'.",
        "In the shell, `OnStop` is synchronous, so it calls `StopAsync(...).GetAwaiter().GetResult()`. Blocking like that is normally a mistake (module 22). A Windows service thread has no synchronization context, so here it cannot deadlock, and there is nothing else for that thread to do.",
        "The timeout must be shorter than what Windows allows for stopping. The shell asks for 25 seconds with `RequestAdditionalTime` and gives the work 20.",
    ]


class S29E3a(Sol):
    title = "29 · Solution 3a · LayeredSettings.TryGet"
    goal = "Traced with three layers (defaults, file, environment) and the key Erp:Url"
    module, anchor = "29", "public bool TryGet"
    steps = [
        ("for (var i = _layers.Count - 1", "Start at the LAST layer, the strongest.", "i = 2: environment"),
        ("_layers[i].TryGetValue(key, out value)", "Does the environment set this key?", "no"),
        ("for (var i = _layers.Count - 1", "One layer down.", "i = 1: file"),
        ("_layers[i].TryGetValue(key, out value)", "The file does. Its value goes straight into the out parameter.", "https://erp.plant1\nreturn true"),
        ("value = null", "Only reached when no layer has the key.", ""),
        ("return false", "", ""),
    ]
    why = [
        "The loop runs backwards because the layers are stored weakest first, which is the natural order to list them: defaults, then what overrides them.",
        "Returning at the first hit is what 'override' means. The default for `Erp:Url` in layer 0 is never looked at.",
        "The result is decided key by key. `Poll:Seconds` can come from the environment while `Erp:Url` comes from the file. No layer has to be complete.",
        "The constructor copied each layer into a dictionary that ignores case. Environment variables on Windows are not case-sensitive, and nobody should have to remember whether it was `Erp:Url` or `ERP:URL`.",
        "`value = null` before `return false` is required by the compiler: an `out` parameter must be assigned on every path. It is also the honest answer.",
        "This is the heart of `Microsoft.Extensions.Configuration`, which you would use in a real project on Framework and on modern .NET alike.",
    ]


class S29E3c(Sol):
    title = "29 · Solution 3c · LayeredSettings.GetInt"
    goal = "Traced with Poll:Seconds set to the text 3O (a letter O) and a default of 5"
    module, anchor = "29", "public int GetInt"
    steps = [
        ("!TryGet(key, out value)", "Is the key set anywhere?", "yes: \"3O\""),
        ("int.TryParse(", "Is that a whole number?", "\"3O\": no"),
        ("throw new ConfigurationException(", "Then stop, and say exactly what is wrong.", "names the key\nand shows '3O'"),
        ("if (!TryGet(key, out value)) return defaultValue", "The other path: a key that is set nowhere quietly takes the default.", "returns 5"),
    ]
    why = [
        "Missing and wrong are different. A missing optional setting has a sensible default. A setting that somebody *typed* and that cannot be used is a mistake, and hiding it behind the default makes the person who typed it lose hours.",
        "The message names the key and quotes the value. Whoever reads it in the Event Log can fix it without opening the source code.",
        "`CultureInfo.InvariantCulture` (module 22): how a number is written must not depend on the language of the server. It matters more for decimals and dates, and it is a habit worth having everywhere configuration is parsed.",
        "`TryParse` instead of `Parse` with a `catch`: the bad case is expected, so it is handled with an `if`, and the exception that leaves is the informative one.",
        "Call these methods once, at start-up, for every setting, before the service reports 'started'. A service that refuses to start is noticed at once. One that fails on its first night shift is not.",
    ]


class S29E4a(Sol):
    title = "29 · Solution 4a · Secrets.Resolve"
    goal = "Traced with the configured value secret:SqlPassword"
    module, anchor = "29", "public static string Resolve"
    steps = [
        ("configured == null || !configured.StartsWith(Prefix", "A reference, or an ordinary value?", "starts with secret:\ngo on"),
        ("configured.Substring(Prefix.Length)", "The name is what follows the prefix.", "name = SqlPassword"),
        ("!store.TryGet(name, out secret)", "Ask the store.", "found"),
        ("return secret", "The real value, for use in memory.", "(the password)"),
        ("throw new SecretNotFoundException(name)", "The other ending: the store does not know that name.", "names the secret,\nnever a value"),
    ]
    why = [
        "The configuration file now contains nothing worth stealing. It can be committed, copied to the next plant and attached to a ticket.",
        "Ordinary values pass through untouched, so every setting can go through `Resolve` without the caller knowing which ones are secrets.",
        "`StringComparison.Ordinal`: the prefix is a fixed technical marker, so it is compared exactly. A value like `Secret:` with a capital letter is just a value. Being strict here avoids surprising lookups.",
        "The exception carries the *name*. Names are safe to log, and the name is what the operator needs. No code path here ever puts a secret's value into a message.",
        "`ISecretStore` is an interface. On one server it reads a file protected with Windows DPAPI, on another it calls a vault, and in the tests it is a dictionary. The calling code is the same.",
        "Resolve once at start-up and keep the result in memory. That also makes a missing secret a start-up failure with a clear name, instead of a mystery at three in the night.",
    ]


class S29E4b(Sol):
    title = "29 · Solution 4b · Secrets.Redact"
    goal = "Traced with Server=sql01;User Id=svc;Password=a=b"
    module, anchor = "29", "public static string Redact"
    steps = [
        ("connectionString.Split(';')", "Cut into parts.", "[Server=sql01,\n User Id=svc,\n Password=a=b]"),
        ("parts[i].IndexOf('=')", "Where is the FIRST equals sign of this part?", "Server=sql01: at 6"),
        ("parts[i].Substring(0, equals)", "The key is everything before it.", "key = Server"),
        ("SensitiveKeys.Contains(key.Trim())", "Is that a key whose value gives access?", "Server: no"),
        ("parts[i].IndexOf('=')", "Third part. The password itself contains an equals sign.", "Password=a=b: at 8"),
        ("SensitiveKeys.Contains(key.Trim())", "", "Password: yes"),
        ("parts[i] = key + \"=***\"", "Replace the whole rest of the part.", "Password=***"),
        ("string.Join(\";\", parts)", "Put it together again.", "Server=sql01;\nUser Id=svc;\nPassword=***"),
    ]
    why = [
        "The key is kept and only the value is masked. The log line still shows which server and which user, which is what you need to diagnose a failed connection.",
        "`IndexOf('=')` finds the first equals sign, and everything after it is the value. Splitting the part at every `=` would mask `a` and leave `=b` in the log.",
        "The set of sensitive keys ignores case, and the key is trimmed for the lookup. Real connection strings say `PASSWORD`, `pwd` and ` Password `.",
        "It is a deny-list: it masks what it knows. For your own formats, the safer design is the other way round, to log only the fields you have decided are safe.",
        "A value in quotes may contain a semicolon, which this simple split does not handle. For SQL Server strings in production, use `SqlConnectionStringBuilder`: set `Password` to a mask and log its `ConnectionString`. The exercise shows the idea without a database library.",
        "Redaction belongs in one place, where connection strings become text for a log. Relying on every caller to remember it fails on the first one who does not.",
    ]


class S29E5a(Sol):
    title = "29 · Solution 5a · TraceContext.TryParse"
    goal = "Traced with 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
    module, anchor = "29", "public static bool TryParse"
    steps = [
        ("context = null", "The out parameter gets its 'no result' value first.", ""),
        ("header.Split('-')", "Cut at the dashes.", "4 parts"),
        ("parts.Length != 4", "", "4: fine"),
        ("parts[0] != \"00\"", "The version this code understands.", "00: fine"),
        ("!IsLowerHex(parts[1], 32) || IsAllZero(parts[1])", "The trace id: 32 lower-case hex digits, and not all zero.", "4bf9...4736: fine"),
        ("!IsLowerHex(parts[2], 16) || IsAllZero(parts[2])", "The span id: 16 of them.", "00f0...02b7: fine"),
        ("!IsLowerHex(parts[3], 2)", "The flags: 2.", "01: fine"),
        ("Convert.ToInt32(parts[3], 16) & 1", "Read the flags as a number, keep the lowest bit.", "01 & 1 = 1\nsampled = true"),
        ("new TraceContext(parts[1], parts[2], null, sampled)", "Everything checked. Build the context.", "return true"),
    ]
    why = [
        "One rule per line, each ending the method with `false`. It reads like the specification, and when a header is rejected you can see which rule did it by stepping through.",
        "It never throws. The header was written by another program, possibly a broken or hostile one. A bad header must cost one `false`, after which the caller simply starts a new trace.",
        "`context = null` at the top means every early `return false` leaves the out parameter in a defined state without repeating the assignment.",
        "Strict on purpose: exact lengths, lower case only, no all-zero ids. Whatever is accepted here is passed on to other programs, and a lenient parser turns one malformed header into a broken trace three systems later.",
        "Only version `00` is accepted. The specification describes how to read future versions leniently; real libraries implement that. For a first implementation, refusing what you do not know is the safe choice.",
        "The flags are a bit field. Only the lowest bit, 'sampled', has a meaning today, so `& 1` reads it and ignores the rest.",
        "In production this is `System.Diagnostics.Activity` and `ActivityContext.TryParse`. Knowing the format lets you read a trace id out of a log line, a queue message or a network capture by eye.",
    ]


class S29E5b(Sol):
    title = "29 · Solution 5b and 5c · CreateChild and ToHeader"
    goal = "Traced in the MES service: it received span 1111 of trace 4bf9, and now calls the ERP adapter"
    module, anchor = "29", "public TraceContext CreateChild"
    steps = [
        ("new TraceContext(TraceId, newSpanId, SpanId, Sampled)", "A new object: same journey, my own step, and the caller's step as its parent.", "trace  4bf9...\nspan   2222...\nparent 1111..."),
    ]
    why = [
        "The trace id is copied, never created. One id for the whole journey is the entire point.",
        "The span id is new for every step. In a trace viewer each span becomes one bar, and the parent ids are what arranges the bars into a tree.",
        "`this.SpanId` becomes the child's `ParentSpanId`. That one assignment is the link from cause to effect.",
        "The method returns a new object and changes nothing. A context can be shared between threads and captured in lambdas without anyone being able to alter it under you.",
        "The new span id is passed in. Production creates 8 random bytes and writes them as hex; tests pass fixed values, so their results are repeatable.",
        "`ToHeader` is the mirror of `TryParse`: `00-` + trace id + `-` + **this** span id + `-` + flags. It writes the child's span id, so the next program records the right parent. Forwarding the incoming header unchanged would make two steps claim the same id.",
        "The sampled flag is inherited. The decision whether to record a trace in detail is made once, at the start, and every program follows it. Otherwise you would get traces with holes.",
    ]


class S29E6b(Sol):
    title = "29 · Solution 6a and 6b · TraceScope.Begin and Dispose"
    goal = "Traced with an outer scope for trace A, and an inner scope for a child span"
    module, anchor = "29", "public static IDisposable Begin"
    steps = [
        ("var previous = Ambient.Value", "Outer scope begins. What is current right now?", "previous = null"),
        ("Ambient.Value = context", "Now trace A is current, for this flow of work.", "current = A"),
        ("return new Restorer(previous)", "The caller's 'using' holds on to this.", "restorer(null)"),
        ("var previous = Ambient.Value", "Inner scope begins, inside the first.", "previous = A"),
        ("Ambient.Value = context", "", "current = A/child"),
        ("return new Restorer(previous)", "At the inner closing brace, its Dispose sets Ambient.Value = _previous.", "current = A again"),
    ]
    why = [
        "`AsyncLocal<T>` is the whole trick. Its value belongs to the current flow of execution: it is copied into every task and continuation started from here, so it is still there after an `await`, on whatever thread the work continues. Another request, started elsewhere, has its own copy.",
        "A `static` field would be shared by all requests. `[ThreadStatic]` would be lost at the first `await`, when the work moves to another thread and the value stays behind on the old one.",
        "`Begin` reads the old value before writing the new one, and `Dispose` restores exactly that. Restoring 'the previous', not 'null', is what makes nesting work.",
        "Returning an `IDisposable` lets the caller write `using (TraceScope.Begin(context)) { ... }`. The closing brace restores the old value even when the block is left by an exception.",
        "Values flow down into called code and not back up. If a method you await sets the value, you do not see that change afterwards. It protects callers from their callees, and it is the reason the scope is opened by the code that owns the block.",
        "`Restorer` is a private nested class. Nobody outside needs to know it exists; they only see `IDisposable`.",
        "`Activity.Current` in .NET, and the logging scopes of `ILogger`, Serilog's `LogContext` and NLog's scope context are all built this way.",
    ]


class S29E6c(Sol):
    title = "29 · Solution 6c · TraceScope.Format"
    goal = "Traced with a log call twenty methods deep inside a request with trace 4bf9..., span 2222..."
    module, anchor = "29", "public static string Format"
    steps = [
        ("var context = Ambient.Value", "Read the ambient value once. No parameter brought it here.", "trace 4bf9...\nspan 2222..."),
        ("context == null", "Is this line part of a trace at all?", "yes, it is"),
        ("\"[trace=\" + context.TraceId", "Put the ids in front of the message.", "[trace=4bf9... span=2222...]\nOrder 4711 finished"),
        ("return \"[trace=-] \" + message", "For a line outside any request, such as 'Service started'.", "[trace=-] Service started"),
    ]
    why = [
        "The method takes only the message. The ids come from the ambient context, so no method between the request handler and this line had to carry them.",
        "The value is read once into a local. Reading `Ambient.Value` twice is harmless here, but 'read once, then decide' is the habit that keeps check-then-use code correct.",
        "Lines outside a trace are marked `trace=-` instead of having no prefix. Every line then has the same shape, which makes log files easy to search and to parse.",
        "Fixed field names, `trace=` and `span=`. 'Show me everything for trace 4bf9' is then one search across the log files of every program, and that search is the reason for all of exercises 5 and 6.",
        "Real logging libraries do this as an *enricher*: they attach trace and span ids as structured properties of every event, so no call site has to call a format method at all.",
    ]


class S29E7a(Sol):
    title = "29 · Solution 7a · HealthChecker.CheckOneAsync"
    goal = "Traced with the check 'erp', whose call times out"
    module, anchor = "29", "public static async Task<HealthEntry> CheckOneAsync"
    steps = [
        ("await check.Check()", "Ask the dependency.", "throws TimeoutException"),
        ("catch (Exception error)", "Whatever went wrong while asking,", ""),
        ("HealthStatus.Unhealthy, error.Message", "is itself the answer: this dependency is not all right.", "erp: Unhealthy\n(No answer in 5 s)"),
        ("new HealthEntry(check.Name, result.Status, result.Description)", "The ordinary path: the check answered, and its answer is passed on.", "sql: Healthy (ok)"),
    ]
    why = [
        "A method that cannot throw. For a health check, an exception is not an interruption of the result, it is the result.",
        "Because of that, `CheckAsync` can run many of these together and be certain that all of them finish with an entry.",
        "`catch (Exception)` is correct here, as in module 28's hub: every failure has the same meaning, and it is reported through the return value, not hidden.",
        "Only `error.Message` is kept, not the stack trace. Health output is read by monitoring systems and shown on dashboards. Even the message deserves a look: make sure your checks cannot put a connection string into it.",
        "Real checks need a timeout of their own (module 24). A check that hangs makes the whole health endpoint hang, and a monitor that gets no answer cannot tell you which dependency is to blame.",
    ]


class S29E7b(Sol):
    title = "29 · Solution 7b · HealthChecker.CheckAsync"
    goal = "Traced with three checks: sql (healthy), buffer (degraded), erp (throws)"
    module, anchor = "29", "public static async Task<HealthReport> CheckAsync"
    steps = [
        ("checks.Select(CheckOneAsync)", "One CheckOneAsync per check, all started as WhenAll walks through them.", "3 checks running"),
        ("await Task.WhenAll(", "Wait for all three. None of them can throw.", "[Healthy, Degraded,\n Unhealthy]"),
        ("var worst = HealthStatus.Healthy", "Start optimistic.", "worst = Healthy"),
        ("entry.Status > worst", "sql: Healthy. Not worse.", "worst = Healthy"),
        ("entry.Status > worst", "buffer: Degraded is 1, Healthy is 0.", "worst = Degraded"),
        ("entry.Status > worst", "erp: Unhealthy is 2.", "worst = Unhealthy"),
        ("new HealthReport(worst, entries)", "One status for machines, the list for people.", "Unhealthy + 3 entries"),
    ]
    why = [
        "The checks run at the same time. The whole report takes as long as the slowest dependency, not as long as all of them together, so the endpoint answers before the monitor's own timeout.",
        "`Task.WhenAll` returns the results in the order of the tasks, not in the order they finished. The report lists the dependencies the same way every time.",
        "`Select(CheckOneAsync)` passes the method as the function to apply. It is the short form of `Select(check => CheckOneAsync(check))`.",
        "'Worst' is a plain comparison because the enum was declared in order of severity: Healthy 0, Degraded 1, Unhealthy 2. Declaring an enum's values deliberately is what makes this line safe.",
        "With no checks the loop does nothing and the answer is Healthy. A service with no dependencies that answers at all is, in fact, fine.",
        "The report keeps every entry. 'Unhealthy' alone starts an investigation; 'erp: no answer in 5 s' finishes it.",
        "`ToHttpStatus` (7c) maps this for an endpoint: 503 only for Unhealthy. Degraded answers 200, so that a load balancer does not remove a server that still works, while the body still carries the warning.",
    ]
