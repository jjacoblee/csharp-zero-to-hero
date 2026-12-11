from lib import *


class S27E1a(Sol):
    title = "27 · Solution 1a · Chunker.Chunk"
    goal = "Traced with Chunk(null, 3), then with Chunk(rows, 3)"
    module, anchor = "27", "public static IEnumerable<IReadOnlyList<T>> Chunk<T>"
    steps = [
        ("source == null", "An ordinary method: this line runs the moment Chunk is called.", "source = null\nthrows at the call"),
        ("size < 1", "Second call, with real rows. The size is checked just as early.", "size = 3: fine"),
        ("return ChunkIterator(source, size)", "Hand back the lazy sequence. Calling an iterator method runs none of its code yet.", "nothing read so far"),
    ]
    why = [
        "A method that contains `yield` does not run when it is called. Its body starts at the first `MoveNext`, which is the first step of somebody's `foreach`. Checks placed there fire late, far from the wrong call, or never if the result is not enumerated.",
        "So the work is split: an ordinary method that validates immediately, and a private iterator that does the lazy part. Every LINQ operator in the framework is built this way.",
        "`ArgumentOutOfRangeException` for the size, with the parameter name. A chunk size of zero would otherwise produce a loop that never yields and never ends.",
    ]


class S27E1b(Sol):
    title = "27 · Solution 1b · Chunker.ChunkIterator"
    goal = "Traced with the items 1 to 8 and size 3"
    module, anchor = "27", "private static IEnumerable<IReadOnlyList<T>> ChunkIterator<T>"
    steps = [
        ("new List<T>(size)", "Runs when the caller asks for the first chunk. A list with room for three.", "chunk = []"),
        ("foreach (var item in source)", "Pull ONE item from the source.", "item = 1"),
        ("chunk.Add(item)", "", "chunk = [1]"),
        ("chunk.Count == size", "Full yet?", "1 == 3: no"),
        ("chunk.Add(item)", "Two more items are pulled and added.", "chunk = [1, 2, 3]"),
        ("yield return chunk", "Hand the chunk to the caller and PAUSE right here. Item 4 has not been read.", "caller works on\n[1, 2, 3]"),
        ("chunk = new List<T>(size)@2", "The caller asks for the next chunk: execution resumes with a brand-new list.", "chunk = []"),
        ("yield return chunk", "Three items later, the second chunk goes out.", "[4, 5, 6]"),
        ("chunk.Add(item)", "Items 7 and 8. Then the source is at its end and the loop finishes.", "chunk = [7, 8]"),
        ("if (chunk.Count > 0) yield return chunk", "The leftover is a chunk too. With 6 items it would be empty, and nothing would be yielded.", "[7, 8]"),
    ]
    why = [
        "`yield return` is what makes this lazy. The method stops at that line until the caller wants more, so the source is read only as far as the chunks that were actually asked for. `Take(2)` on an endless source reads six items and stops.",
        "`chunk = new List<T>(size)`, not `chunk.Clear()`. The caller still holds the list that was just handed out. Clearing it would empty the caller's chunk; reusing it would make every chunk they kept show the last contents.",
        "`new List<T>(size)` reserves room for a full chunk at once, so the list never has to grow and copy itself while it fills.",
        "The final `if` handles both endings with one line: a leftover is yielded, an exact multiple yields nothing extra.",
        "The return type is `IReadOnlyList<T>`: a chunk has a count and an index, which batch-writing code needs, but the caller is not invited to change it.",
        "On .NET 6 and later this is `source.Chunk(size)`. On .NET Framework this small file is the standard thing to carry from project to project.",
    ]


class S27E2a(Sol):
    title = "27 · Solution 2a · MicroBatcher.Add"
    goal = "Traced with maxSize 3 and three readings arriving"
    module, anchor = "27", "public IReadOnlyList<T> Add"
    steps = [
        ("lock (_gate)", "One thread at a time from here to the closing brace.", ""),
        ("_buffer.Count == 0", "Is this the first item of a new batch?", "buffer empty: yes\n_oldest = 06:00:00.0"),
        ("_buffer.Add(item)", "", "buffer = [r1]"),
        ("_buffer.Count >= _maxSize", "Full?", "1 >= 3: no\nreturns null"),
        ("_buffer.Count == 0", "Second reading. The buffer is not empty, so _oldest stays as it is.", "_oldest = 06:00:00.0"),
        ("_buffer.Add(item)", "Third reading.", "buffer = [r1, r2, r3]"),
        ("_buffer.Count >= _maxSize", "Full. TakeBuffer hands out this list and puts an empty one in its place.", "returns [r1, r2, r3]\nbuffer = []"),
    ]
    why = [
        "Everything that reads or writes `_buffer` and `_oldest` is inside one `lock`. Checking the count, adding, and swapping the buffer must be one indivisible action, or two threads can both see 'not full', or add to a list that was just handed out.",
        "`_oldest` is set only when the buffer is empty, before the add. It marks the arrival of the first item of the current batch, which is what `Tick` needs.",
        "The method returns the batch. It does not write it. The caller sends it to the database *outside* the lock, so other threads keep adding while the slow write runs.",
        "`TakeBuffer` swaps in a new list. The caller receives the old one and nobody else has a reference to it, so it can be used without any further locking.",
        "`>=` and not `==`. It can never be more with this code, but a comparison that would also survive a future change costs nothing.",
        "`null` means 'nothing to write yet'. Most calls return it, and returning an empty list each time would allocate for no reason.",
    ]


class S27E2b(Sol):
    title = "27 · Solution 2b · MicroBatcher.Tick"
    goal = "Traced with maxWait 2 s and two readings that arrived at 03:00:00"
    module, anchor = "27", "public IReadOnlyList<T> Tick"
    steps = [
        ("lock (_gate)", "The timer thread takes the same lock as the adding threads.", ""),
        ("_buffer.Count == 0 || now - _oldest < _maxWait", "First tick, one second later. Something is waiting, but not for long enough.", "now - _oldest = 1 s\n1 s < 2 s: return null"),
        ("_buffer.Count == 0 || now - _oldest < _maxWait", "Next tick, at 03:00:02.", "2 s < 2 s: false"),
        ("return TakeBuffer()", "Hand out what is there, however little.", "returns [r1, r2]\nbuffer = []"),
        ("_buffer.Count == 0 || now - _oldest < _maxWait", "A tick with nothing waiting. The first half of the condition answers, and _oldest is not even looked at.", "empty: return null"),
    ]
    why = [
        "This is the second trigger. Without it a quiet period leaves a few items in the buffer for hours, and to the people watching a dashboard that looks like a machine that stopped reporting.",
        "The wait is measured from `_oldest`, the first item of the batch. Measuring from the newest item would let a slow, steady trickle postpone the flush for ever.",
        "The empty check comes first in the `||`. After a batch has been taken, `_oldest` still holds an old time, and without that check an empty buffer would look long overdue.",
        "`now` is a parameter, as everywhere in this track. The timer passes `DateTime.UtcNow`; the tests pass whatever moment they want to examine.",
        "The maximum delay a reading can suffer is `maxWait` plus one timer interval. Choose both from what the data is used for: two seconds is nothing on a trend chart.",
    ]


class S27E3a(Sol):
    title = "27 · Solution 3a · BulkLoader.LoadAsync"
    goal = "Traced with 250 rows and a batch size of 100"
    module, anchor = "27", "public async Task<LoadReport<T>> LoadAsync"
    steps = [
        (("var written = 0", "var rejected"), "What will be reported at the end.", "written = 0\nrejected = []"),
        ("for (var start = 0", "Walk through the rows in steps of one batch.", "start = 0, 100, 200"),
        ("rows.Skip(start).Take(_batchSize).ToList()", "Cut out the next piece. Take stops at the end, so the last piece is simply shorter.", "rows 201 to 250\n(50 rows)"),
        ("written += await WriteOrSplitAsync", "Write it. The helper returns how many of its rows went in, and adds refused rows to the list.", "written = 250"),
        ("return new LoadReport<T>", "", "Written = 250\nRejected = []"),
    ]
    why = [
        "This method only cuts and counts. Everything about failure lives in `WriteOrSplitAsync`, so each of the two methods has one job.",
        "One `rejected` list is passed down into every call. Because the first half of a split is always tried before the second, the rejected rows end up in their original order without any sorting.",
        "The batches are written one after another, not in parallel. Bulk loads into one table mostly compete with each other for the same locks, and a sequential load keeps the order of the file.",
        "The result is a report, not a `bool` and not an exception. 'Loaded 9,999 rows, these 1 were refused' is the answer the person who started the import needs.",
    ]


class S27E3b(Sol):
    title = "27 · Solution 3b · BulkLoader.WriteOrSplitAsync"
    goal = "Traced with the batch [1, 2, X, 4], where X is a row the database refuses"
    module, anchor = "27", "private async Task<int> WriteOrSplitAsync"
    steps = [
        ("await _writeBatch(batch)", "Try the whole batch in one round trip.", "[1, 2, X, 4]\nrefused"),
        ("catch (BatchRejectedException)", "The database said: something in this batch is wrong.", ""),
        ("batch.Count == 1", "A single row?", "4 rows: no"),
        ("var half = batch.Count / 2", "Cut it in two.", "half = 2"),
        ("var first = await WriteOrSplitAsync(batch.Take(half)", "The method calls itself with the first half. That one goes in.", "[1, 2]: written\nfirst = 2"),
        ("var second = await WriteOrSplitAsync(batch.Skip(half)", "And with the second half, which is refused and split again inside that call.", "[X, 4]: refused\nthen [X] and [4]"),
        ("batch.Count == 1", "Inside the call for [X]: a refused batch of one row.", "1 row: yes"),
        ("rejected.Add(batch[0])", "That row is the culprit. Record it and report zero rows written.", "rejected = [X]\nreturns 0"),
        ("return first + second", "Back at the top: add up what the halves achieved.", "2 + 1 = 3"),
    ]
    why = [
        "Each split halves the number of suspects. One bad row in a batch of 1,000 is found with about 20 round trips. Writing that batch row by row would take 1,000.",
        "The `batch.Count == 1` case is what ends the recursion. Without it a single bad row is split into nothing and itself, for ever.",
        "Only `BatchRejectedException` is caught. A timeout or a dropped connection says nothing about the rows. Splitting on those would 'find' that every row is bad, one failed round trip at a time. Those exceptions pass through, and the caller retries the load later (module 24).",
        "First half, then second half, each awaited before the next starts. That keeps the rejected rows in file order.",
        "This depends on `_writeBatch` being all or nothing. With `SqlBulkCopy` that means giving it a transaction. If half a batch could stay behind after a failure, the retry of its halves would insert those rows twice.",
        "The depth of the recursion is the number of halvings, about 10 for a batch of 1,000. There is no risk to the stack.",
    ]


class S27E4(Sol):
    title = "27 · Solution 4 · PagedReader.ForEachPageAsync"
    goal = "Traced with 25 products and a page size of 10"
    module, anchor = "27", "public async Task<int> ForEachPageAsync"
    steps = [
        (("var lastKey = 0", "var total = 0"), "Start before the first key.", "lastKey = 0\ntotal = 0"),
        ("await _fetchPageAfter(lastKey, _pageSize)", "One round trip: the next 10 rows with a key above 0.", "rows 1 to 10"),
        ("page.Count == 0", "Nothing came back?", "10 rows: carry on"),
        ("await handlePage(page)", "Give the page to the caller and wait until they are finished with it.", "caller handles\n10 rows"),
        ("total += page.Count", "", "total = 10"),
        ("lastKey = _keyOf(page[page.Count - 1])", "Remember the KEY of the last row. The next question starts from there.", "lastKey = 10"),
        ("page.Count < _pageSize", "Was that a short page?", "10 < 10: no"),
        ("await _fetchPageAfter(lastKey, _pageSize)", "Round two fetches 11 to 20. Round three asks for what comes after 20.", "rows 21 to 25"),
        ("page.Count < _pageSize", "A short page: there cannot be more. No fourth round trip.", "5 < 10: yes, break"),
        ("return total", "", "returns 25"),
    ]
    why = [
        "The position is a key, not a count. 'After key 20' means the same thing whatever was inserted or deleted among the rows already read, so no row is skipped and none comes twice.",
        "In SQL each fetch is `SELECT TOP (@n) ... WHERE Id > @lastKey ORDER BY Id`: one index seek, as cheap for the last page as for the first. `OFFSET` makes the server walk past every skipped row each time.",
        "`await handlePage(page)` sits between two fetches. Only one page is ever alive, and a slow consumer automatically slows the reading down instead of piling up pages in memory.",
        "Two exits. The empty page covers a table whose size is an exact multiple of the page size. The short page saves a pointless round trip in all other cases.",
        "The handler's exceptions are not caught. If a page cannot be processed, reading on would only hide the problem. For a job that must resume, store `lastKey` after each page (module 26) and start from it.",
        "On modern .NET this method would return `IAsyncEnumerable<T>` and be consumed with `await foreach`. That needs C# 8. The callback form works everywhere, including .NET Framework.",
    ]


class S27E5a(Sol):
    title = "27 · Solution 5a · TtlCache.GetOrAdd"
    goal = "Traced with a 5 minute lifetime: a miss at 10:00, a hit at 10:04, a miss at 10:05"
    module, anchor = "27", "public TValue GetOrAdd"
    steps = [
        ("lock (_gate)", "A short lock, only to look.", ""),
        ("_entries.TryGetValue(key, out entry) && now < entry.ExpiresAt", "10:00. Is there a usable entry?", "no entry: false"),
        ("var value = load(key)", "The lock has been left. Load, however long it takes. Other callers are not held up.", "value = recipe 7 v1"),
        ("_entries[key] = new Entry", "A second short lock, to store the value with its expiry time.", "expires at 10:05\nMisses = 1"),
        ("_entries.TryGetValue(key, out entry) && now < entry.ExpiresAt", "10:04. The entry is there and not yet expired.", "10:04 < 10:05: true"),
        ("return entry.Value", "A hit. load is not called.", "Hits = 1\nreturns recipe 7 v1"),
        ("_entries.TryGetValue(key, out entry) && now < entry.ExpiresAt", "10:05 exactly. 'Before the expiry time' is no longer true.", "10:05 < 10:05: false"),
        ("var value = load(key)", "So it is loaded again, and gets a fresh five minutes.", "value = recipe 7 v2"),
    ]
    why = [
        "Two short locks with the load between them. Holding one lock across `load` would make every caller of every key queue behind the slowest load in progress.",
        "The price of that: two callers who miss the same key at the same moment both load it. For a cheap load that is acceptable. For an expensive one, combine this with the shared `Lazy<Task<T>>` of module 16, exercise 3.",
        "The lifetime is fixed from the moment of loading. Reading does not extend it. A copy of someone else's data should be renewed on a schedule, however popular it is.",
        "`now < entry.ExpiresAt` makes the boundary unambiguous: at the expiry instant the entry is expired.",
        "If `load` throws, the second lock is never reached. Nothing is stored and the next caller tries again. A cached failure would turn a blip into five minutes of errors.",
        "`null` is stored like any other value. 'No such recipe' is worth remembering too, or every wrong number becomes a database query. This is called negative caching.",
        "Expired entries are replaced when they are asked for again, but never removed otherwise. With an unbounded set of keys, add a size limit or a periodic sweep, or use `MemoryCache`, which has both.",
    ]


class S27E6(Sol):
    title = "27 · Solution 6 · StaleOnErrorCache.GetAsync"
    goal = "Traced with fresh 5 min, usable 8 h. Loaded at 06:00. Asked again at 08:00 while the ERP is down"
    module, anchor = "27", "public async Task<Cached<TValue>> GetAsync"
    steps = [
        (("Entry entry;", "_entries.TryGetValue(key, out entry)"), "Take the entry out under a short lock. It is null when the key is unknown.", "entry: recipe 7\nloaded at 06:00"),
        ("entry != null && now - entry.LoadedAt < _freshFor", "Still fresh?", "age 2 h < 5 min: no"),
        ("var value = await load(key)", "Not fresh, so the owner is asked first. Always.", "TimeoutException:\nERP did not answer"),
        ("catch (Exception) when (entry != null", "The filter decides whether this catch applies: is there an old value, and is it young enough?", "age 2 h < 8 h: yes"),
        ("return new Cached<TValue>(entry.Value, CacheSource.Stale", "Hand out the old value, labelled as stale, with the time it was really loaded.", "recipe 7, Stale\nloaded at 06:00"),
        ("catch (Exception) when (entry != null", "The same request at 14:30: the filter is false, so the catch does not apply at all.", "age 8.5 h < 8 h: no\nexception passes"),
        ("_entries[key] = new Entry", "Once the ERP answers again: store the new value, and the clock starts over.", "loaded at 14:40"),
        ("return new Cached<TValue>(value, CacheSource.Loaded, now)", "", "recipe 7 v2, Loaded"),
    ]
    why = [
        "The exception filter (`when`) keeps the two failure cases apart without nested `if`s. When it is false the exception travels on untouched, with its original stack trace, exactly as if there were no `catch`.",
        "On the stale path nothing is written. The entry keeps its `LoadedAt`, so it does not become fresh again, and the very next request asks the ERP once more. The cache recovers by itself the moment the owner is back.",
        "The return type is `Cached<TValue>`, not `TValue`. Whether a value is two seconds or two hours old is the caller's business: a display shows 'as of 06:00', a booking step may refuse to proceed.",
        "There is no `await` inside a `lock`; the compiler would reject it. The entry is copied out under a short lock into a local variable, and the slow work happens outside.",
        "`usableFor` is a business decision, not a technical one. Ask the people responsible for quality how old a recipe may be before running with it is worse than stopping.",
        "During a long outage every request still pays for a failed call. Put a circuit breaker (module 13) or a short 'do not retry before' time around the load, so that the timeout is not paid on every request.",
    ]


class S27E7a(Sol):
    title = "27 · Solution 7a · BatchLoader.LoadAsync"
    goal = "Traced with requests for product 7, product 9, and product 7 again"
    module, anchor = "27", "public Task<TValue> LoadAsync"
    steps = [
        ("_pending.TryGetValue(key, out source)", "Is somebody already waiting for this key?", "key 7: no"),
        ("source = new TaskCompletionSource<TValue>()", "Create a promise: a task that will be completed by hand later.", "promise for 7"),
        ("_pending.Add(key, source)", "Put it on the list of things to fetch.", "pending: 7"),
        ("return source.Task", "The caller gets the unfinished task. No round trip has happened.", "task: not completed"),
        ("_pending.Add(key, source)", "Product 9: the same steps.", "pending: 7, 9"),
        ("_pending.TryGetValue(key, out source)", "Product 7 again. It is already on the list.", "key 7: yes"),
        ("return source.Task", "The very same task is returned. Both callers will get one result from one fetch.", "pending: 7, 9"),
    ]
    why = [
        "The method is not `async` and awaits nothing. Its whole job is to hand out a task that somebody else will complete. `TaskCompletionSource<T>` is the tool for exactly that.",
        "`_pending` is a dictionary, so each key is on the list once however often it is asked for. Forty order lines with five different products become a fetch of five keys.",
        "Returning the same task for the same key means the callers share the result and the failure. Nobody can get a different answer for the same key within one batch.",
        "No lock. A loader belongs to one request or one job run and is used from one logical thread, like a `DbContext`. Shared between threads it would need one.",
    ]


class S27E7b(Sol):
    title = "27 · Solution 7b · BatchLoader.DispatchAsync"
    goal = "Traced with 7, 9 and 999 waiting. Product 999 does not exist"
    module, anchor = "27", "public async Task DispatchAsync"
    steps = [
        ("_pending.Count == 0", "Nothing waiting means no round trip.", "3 waiting: carry on"),
        ("new Dictionary<TKey, TaskCompletionSource<TValue>>(_pending)", "Take a private copy of the list ...", "batch: 7, 9, 999"),
        ("_pending.Clear()", "... and empty the shared one, BEFORE the await. New requests start a new list.", "pending: (empty)"),
        ("await _loadMany(batch.Keys.ToList())", "The one round trip, for all keys.", "WHERE Id IN (7, 9, 999)\nfound: 7 and 9"),
        ("found.TryGetValue(pair.Key, out value)", "Go through the promises. Was this key found?", "7: yes"),
        ("pair.Value.SetResult(value)", "Keep the promise. Whoever awaits this task continues now.", "task 7: product 7"),
        ("pair.Value.SetException(new KeyNotFoundException", "999 is not in the result. Only ITS task fails.", "task 999: faulted"),
        ("source.TrySetException(error)", "Had the round trip itself failed: every waiting task gets that error.", "not reached here"),
    ]
    why = [
        "Copy and clear before the `await`. While the fetch is running, other code can call `LoadAsync`. Those keys go into the now-empty `_pending` and wait for the next dispatch. Clearing afterwards would wipe them, and their tasks would never complete.",
        "A missing key fails one task. One wrong product number on one order line must not take the other thirty-nine down with it.",
        "A failed fetch is delivered *through the tasks*, and `DispatchAsync` itself does not throw. Every caller that awaits its task sees the real error. A task left unfinished would make its caller wait for ever, which is far harder to diagnose than an exception.",
        "`TrySetException` in the `catch`, because some tasks may already have been completed when the error occurred. `SetException` on a finished task would throw a second, misleading exception.",
        "`batch.Keys.ToList()` is where chunking belongs when a batch can exceed the 2,100 parameters SQL Server accepts: cut the keys into chunks, fetch each, and merge the results.",
        "Real implementations dispatch automatically, at the end of the current turn or after a few milliseconds. Explicit dispatch is the same mechanism with the timing in your hands, and that makes it easy to test.",
    ]
