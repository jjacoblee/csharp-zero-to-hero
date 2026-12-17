# 27 · Batching, chunking, caching and loaders

**Level:** advanced · **Time:** 6–7 hours · **Prerequisites:** 03, 04, 06, 22 (16, 21 and 24 help)

> **Who this is for:** your code is correct and too slow, or correct and falls over on the big
> file. Almost always the reason is the same: too many trips to another system, or too much held
> in memory at once. This module is the toolbox for that: do many things in **one trip**
> (batching), cut big work into **pieces** (chunking and paging), **remember** answers
> (caching), and collect scattered questions into one (**loaders**). All of it in plain C# that
> runs on .NET Framework.

<!-- real-world:start -->
## Real-world example

**The situation.** The OEE dashboard on 20 screens refreshes every 15 seconds and runs 4,800 queries
a minute. The SQL server is at 90%, and the night-shift import times out.

**What goes wrong.** One round trip per tile, per screen, per refresh. The import reads a 2 GB file
into memory at once and inserts rows one by one. When the database is slow for a minute, every
screen shows an error.

**The solved pattern.** **Fewer trips, smaller pieces, and remember what you just read.** Group many
small requests into one. Read and write big data in chunks and pages. Keep recent answers for a
short time (cache-aside), and show the last good value with its age when the source is down.
Facebook's DataLoader made "ask now, fetch once" famous. Exercises 1 to 4 batch and chunk, 5 and 6
cache, and 7 is the loader that merges requests.

**Interview version:** "Implement an LRU cache."
**Job version:** the same dashboards on 80 queries a minute, still showing numbers when the database
hiccups.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Asking a database or another service for something is like walking to the warehouse. The walk
takes far longer than picking the part off the shelf. A program that needs forty parts and walks
forty times is slow, and no faster computer will help, because the time goes into the walking.
Each walk is called a **round trip**.

Four ideas deal with round trips and with size. They belong together, and real code usually
combines them.

```mermaid
flowchart TB
    subgraph B["Batching: many small things, one trip"]
        direction LR
        b1["40 questions"] --> b2["1 trip"] --> b3["40 answers"]
    end
    subgraph C["Chunking: one huge thing, several manageable trips"]
        direction LR
        c1["1,000,000 rows"] --> c2["pieces of 1,000"] --> c3["one piece in memory at a time"]
    end
    subgraph K["Caching: do not ask again what you just asked"]
        direction LR
        k1["question"] --> k2{"answer kept<br/>and still good?"}
        k2 -->|yes| k3["answer at once"]
        k2 -->|no| k4["ask, and keep the answer"]
    end
    subgraph L["Loader: collect questions, then ask once"]
        direction LR
        l1["'I need product 7'<br/>'I need product 9'<br/>'I need product 7'"] --> l2["one trip for 7 and 9"] --> l3["everyone gets their answer"]
    end
```

**Batching** puts many small operations into one trip: one `INSERT` of a thousand rows instead
of a thousand inserts, one query for forty products instead of forty queries.

**Chunking** is the opposite direction. Something is too big for one trip or for memory: a
million rows, a file of several gigabytes. Cut it into pieces of a sensible size and handle one
piece at a time. Reading a table in pieces is called **paging**.

The two meet in the middle: you batch small things *up* to a good size, and chunk big things
*down* to that same size. A good size is usually a few hundred to a few thousand rows.

**Caching** means keeping an answer for a while so that the same question does not need another
trip. It is the most powerful of the four and the most dangerous, because a kept answer is a
**copy**, and copies go out of date (module 25). Every cache needs a rule for how an old answer
leaves it.

A **loader** solves a problem that the first three cannot: the questions are not in one place.
Forty different pieces of code each need one product. None of them knows about the others, so
none of them can batch. A loader lets each one *ask* without *fetching*, collects the questions,
and makes one trip for all.

### Key terms

| Term | Meaning |
|---|---|
| **round trip** | one request to another system and its answer; the unit that costs time |
| **batch** | several operations sent together in one round trip |
| **chunk** | one piece of something that was cut up because it was too big |
| **paging** | reading a large result in pieces, one page per round trip |
| **keyset paging** | asking for "the next rows after the last key I saw" instead of "skip N rows" |
| **N+1 queries** | one query for a list, then one more query for each of its N items |
| **cache** | a place where answers are kept for a while to avoid asking again |
| **cache hit / miss** | the answer was in the cache / it was not and had to be loaded |
| **time to live (TTL)** | how long a cached answer may be used before it must be loaded again |
| **invalidation** | removing a cached answer because you know it changed |
| **stale** | a cached answer that is older than you would like |
| **stampede** | many callers loading the same missing cache entry at the same moment |
| **loader** | an object that collects single lookups and fetches them together |
<!-- plain-words:end -->

> **On .NET Framework:** everything here is C# 7.3 and runs unchanged, and several of the
> exercises exist *because* of Framework. `Enumerable.Chunk` arrived in .NET 6, so exercise 1 is
> code you will actually keep. `await foreach` over `IAsyncEnumerable` needs C# 8, so paging is
> written with a callback (exercise 4). For caching, Framework has `MemoryCache` in
> `System.Runtime.Caching` built in, and the newer `IMemoryCache` from the
> `Microsoft.Extensions.Caching.Memory` package also installs on Framework. `SqlBulkCopy` is the
> same class on both. `System.Threading.Channels` (module 16) is available as a NuGet package.

## What you need

- Modules 03 (LINQ, `yield return`), 04 (async), 06 (exceptions) and 22 (C# 7.3).
- Helpful: module 16 exercise 3 (a cache that loads once), module 21 exercise 6 (`SqlBulkCopy`),
  module 24 (transient and permanent failures).
- No database. `Support/Data.cs` has a small in-memory product table that **counts round trips**,
  because they are what you are learning to save.

## The short version, for experienced developers

- Measure round trips first. N+1 is the most common performance bug in business software, and
  it hides behind lazy loading and innocent-looking loops.
- Writes: batch them. `SqlBulkCopy` for thousands of rows, a table-valued parameter or a
  multi-row statement for dozens to hundreds. One transaction per batch, so a batch is all or
  nothing. When a batch is refused, bisect to find the bad row. Do not fall back to row by row.
- Streams of single events (telemetry): micro-batch by **size or time, whichever comes first**.
- Reads of large tables: keyset paging (`WHERE Id > @last ORDER BY Id`), one page in memory.
  `OFFSET` gets slower with every page and skips or repeats rows when data changes.
- Caches: decide the lifetime before the first line of code. TTL as the safety net, explicit
  invalidation where you know about the change. Never hold a lock while loading.
- For data a line cannot run without, serve the last known value when the owner is down, and say
  that it is old.
- Scattered single lookups: a per-request loader turns them into one `IN (...)` query.

| You know (TypeScript / Node) | Here |
|---|---|
| lodash `_.chunk(array, n)` | `Enumerable.Chunk` (.NET 6+), or exercise 1 on Framework |
| the `dataloader` package from GraphQL servers | exercise 7 builds its core |
| `lru-cache`, `node-cache` | `MemoryCache` / `IMemoryCache` |
| a `Map<string, Promise<T>>` to share in-flight requests | `ConcurrentDictionary<TKey, Lazy<Task<T>>>` (module 16) |
| `Promise.all` over a list of ids | `Task.WhenAll`, which is still N round trips. Batch instead. |

## Writing many rows to SQL Server

| Rows | Tool | Notes |
|---|---|---|
| 1 to a few | ordinary `INSERT` | not worth anything clever |
| dozens to a few hundred | one statement with a **table-valued parameter**, or a multi-row `INSERT ... VALUES (...), (...)` | a TVP also works for updates and upserts (`MERGE`, or `UPDATE ... FROM @rows`) |
| thousands and more | **`SqlBulkCopy`** (module 21, exercise 6) | fastest by far; insert only, so load into a staging table and merge from there when you need upserts |

```csharp
using (var transaction = connection.BeginTransaction())
using (var bulk = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
{
    bulk.DestinationTableName = "dbo.Readings";
    bulk.BatchSize = 5000;                 // rows per round trip
    bulk.WriteToServer(dataTable);         // or an IDataReader, to stream without a DataTable
    transaction.Commit();                  // the batch is in completely, or not at all
}
```

Two things to know. A parameterised command may carry at most **2,100 parameters**, which caps a
multi-row `INSERT` and an `IN (...)` list alike, so large key lists must be chunked. And Entity
Framework differs by generation: EF Core groups the statements of one `SaveChanges` into
batches by itself, while EF6 on Framework sends one statement per row, which is exactly the
case where a hand-written batch pays off.

## Reading a large table: offset or keyset?

```sql
-- Offset paging: "skip 40,000 rows, give me the next 1,000"
SELECT * FROM dbo.Readings ORDER BY Id OFFSET 40000 ROWS FETCH NEXT 1000 ROWS ONLY;

-- Keyset paging: "give me the next 1,000 rows after the last Id I saw"
SELECT TOP (1000) * FROM dbo.Readings WHERE Id > @lastId ORDER BY Id;
```

| | Offset | Keyset |
|---|---|---|
| Cost of page 500 | the server reads and throws away 499 pages first | the same as page 1: one index seek |
| A row is deleted or inserted while you read | later rows shift: one is skipped or returned twice | nothing shifts; "after Id 41,000" is still the same place |
| Jump to page 37 | possible | not possible; only "next" |
| Use it for | screens where a person clicks through a few pages | exports, sync jobs, anything that reads to the end |

## Caching: the four questions

Answer these before you add a cache, and write the answers next to it.

1. **How old may the answer be?** A recipe may be five minutes old. A stock level shown to a
   person, a few seconds. A stock level used to *decide* a booking: do not cache it at all.
2. **How does an old answer leave?** After a time (TTL), when you know it changed
   (invalidation), or both. TTL alone is simple and always a little wrong. Invalidation alone is
   exact until one path forgets to invalidate. Use invalidation for speed and a TTL as the net.
3. **What happens when many callers miss at once?** See the stampede example in the tour, and
   module 16 exercise 3 for the cure.
4. **What happens when loading fails?** Fail too, or serve the old value and say so (exercise 6).

| Where the cache lives | Good for | Watch out for |
|---|---|---|
| in the process (`MemoryCache`, a dictionary) | fastest; master data, configuration | every instance of the service has its own copy, and they disagree for up to one TTL |
| a shared cache (Redis, or a SQL table) | several instances that must agree; survives a restart | it is a round trip again, and one more system that can be down |
| both, in two levels | high volume | two lifetimes to reason about. `HybridCache` in current .NET packages this; check its supported frameworks before planning on it for Framework |

`MemoryCache.GetOrCreate` and `ConcurrentDictionary.GetOrAdd` do **not** protect against a
stampede: under a race they may run your loader several times.

## Run it

```bash
make examples M=27     # Windows: .\course examples 27    the tour in Examples/BatchingTour.cs
make test M=27         # Windows: .\course test 27        your exercises
make solutions M=27    # Windows: .\course solutions 27   the reference solutions
```

Read `Examples/BatchingTour.cs` first. It counts the round trips of an N+1 loop, shows what
Framework has instead of `Chunk`, compares memory use with and without paging, loses a row to
offset paging, serves an old price from a cache that never forgets, runs a stampede of fifty
callers, and hits the limit of one `IN` list.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

Exercises 1 to 4 are about **size**: chunks, micro-batches, a bulk load that copes with bad
rows, and paging. Exercises 5 and 6 are **caches**. Exercise 7 is the **loader**. They do not
depend on each other.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

As in module 26, anything that needs the time gets it as a parameter, `DateTime now`. Do not
call `DateTime.UtcNow` inside.

### Exercise 1 · Cut it into pieces: `Chunker.Chunk`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Turn a sequence of any length into lists of at most `size` items, without ever holding more than
one such list. File: `Exercises/Chunker.cs`.

**New ideas you will use**

- `yield return` (module 03): a method that hands out one result, pauses, and continues only when the caller asks for the next.
- Such a method does not start running when you call it. It starts at the first `foreach` step. That is the laziness you want, and it is also why argument checks placed inside it would run too late.
- So there are two methods: `Chunk` checks the arguments at once and returns `ChunkIterator(...)`, which contains the `yield`.
- `new List<T>(size)`: a list that already has room for `size` items.

**A plan in plain words**

1. In `Chunk`: throw for a `null` source and for a size below 1. Then return `ChunkIterator(source, size)`.
2. In `ChunkIterator`: start an empty list.
3. For each item of the source: add it. If the list now has `size` items, `yield return` it and start a **new** list.
4. After the loop: if the list is not empty, `yield return` it too.

<details>
<summary>Hint 1</summary>

```csharp
chunk.Add(item);
if (chunk.Count == size)
{
    yield return chunk;
    chunk = new List<T>(size);
}
```

</details>

<details>
<summary>Hint 2</summary>

`chunk = new List<T>(size)`, not `chunk.Clear()`. The caller is still holding the list you just
handed out. Clearing it empties *their* chunk.

</details>

**Common mistakes**

- `source.ToList()` first, "to know the count". That reads the whole source into memory, which is the thing chunking exists to avoid, and it never returns for a source without an end.
- An empty chunk at the end when the count divides evenly. Only yield the rest when there is a rest.
- Reusing one list. Every chunk the caller collected then shows the same, last contents.
- The argument checks inside the iterator. The caller gets the exception in a `foreach` far from the mistake, or never, if the result is not enumerated.

**Check it:** `make test M=27 EX=1` &nbsp;·&nbsp; Windows: `.\course test 27 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Full, or waited long enough: `MicroBatcher`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Sensor readings arrive one at a time, hundreds per second, from many threads. Writing each one
by itself is a round trip per reading. Collect them, and hand out a batch when it is **full** or
when its oldest reading has **waited long enough**, whichever happens first. File:
`Exercises/MicroBatcher.cs`.

**New ideas you will use**

- `lock (_gate) { ... }` (module 16): only one thread at a time is inside. Everything that reads or changes `_buffer` and `_oldest` happens in there.
- `TakeBuffer()` is given: it returns the current list and puts a fresh, empty one in its place.
- Two triggers. `Add` checks the size. `Tick`, called by a timer a few times per second, checks the age.
- `_oldest` is the arrival time of the **first** item in the current buffer.
- Returning `null` for "nothing to write yet".

**A plan in plain words**

`Add(item, now)`, all inside the lock:

1. If the buffer is empty, remember `now` as `_oldest`.
2. Add the item.
3. If the buffer has reached `_maxSize`, return `TakeBuffer()`. Otherwise return `null`.

`Tick(now)`, all inside the lock:

1. If the buffer is empty, or `now - _oldest` is less than `_maxWait`, return `null`.
2. Otherwise return `TakeBuffer()`.

<details>
<summary>Hint 1</summary>

```csharp
lock (_gate)
{
    if (_buffer.Count == 0) _oldest = now;
    _buffer.Add(item);
    ...
}
```

</details>

<details>
<summary>Hint 2</summary>

Set `_oldest` **before** adding, while the buffer is still empty. After the add the count is
never zero.

</details>

**Common mistakes**

- Size only. On a quiet night three readings sit in the buffer until morning, and the dashboard shows a machine that stopped reporting.
- Time only. During a burst the buffer grows without limit.
- Measuring the wait from the newest item. A steady trickle, one reading a second, then postpones the flush for ever. One test does exactly that.
- Writing to the database inside the lock. The batcher only *hands out* the batch. The caller writes it, outside, so that other threads can keep adding.
- No lock, "because `List.Add` is quick". Two threads adding at once lose items or corrupt the list. The last test uses eight.

**Check it:** `make test M=27 EX=2` &nbsp;·&nbsp; Windows: `.\course test 27 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · One bad row in ten thousand: `BulkLoader`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

You load 10,000 rows in batches of 1,000. One row has a part number that is too long, and the
database refuses the whole batch it is in. Write everything that can be written, and report
exactly which rows could not. File: `Exercises/BulkLoader.cs`.

**New ideas you will use**

- `_writeBatch(batch)` writes all rows of a batch or none, and throws `BatchRejectedException` when a row in it is bad.
- **Bisecting**: a refused batch is cut into two halves and each half is tried. A half that goes in is done. A half that is refused is cut again. A refused batch of one row *is* the bad row.
- A method that calls itself (recursion), here with `await`.
- `rows.Skip(start).Take(count).ToList()` to cut a piece out of a list.
- Catching one exception type only: `catch (BatchRejectedException)`.

**A plan in plain words**

`LoadAsync(rows)`:

1. A counter for written rows, and a list for rejected rows.
2. Walk through `rows` in steps of `_batchSize`. For each piece, add the result of `WriteOrSplitAsync(piece, rejected)` to the counter.
3. Return `new LoadReport<T>(written, rejected)`.

`WriteOrSplitAsync(batch, rejected)`:

1. `try`: write the batch and return its count.
2. `catch (BatchRejectedException)`: if the batch has one row, add it to `rejected` and return 0.
3. Otherwise cut it at `batch.Count / 2`, call yourself for the first half, then for the second, and return the sum.

<details>
<summary>Hint 1</summary>

```csharp
for (var start = 0; start < rows.Count; start += _batchSize)
{
    var batch = rows.Skip(start).Take(_batchSize).ToList();
    written += await WriteOrSplitAsync(batch, rejected);
}
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
var half = batch.Count / 2;
var first = await WriteOrSplitAsync(batch.Take(half).ToList(), rejected);
var second = await WriteOrSplitAsync(batch.Skip(half).ToList(), rejected);
return first + second;
```

</details>

**Common mistakes**

- Falling back to one row at a time for the failed batch. That finds the bad row in 1,000 round trips. Halving finds it in about 20.
- Forgetting the "one row" case. A batch of one is then split into zero rows and one row, for ever.
- `catch (Exception)`. When the server is down, every batch "fails", you halve each of them down to single rows, and report 10,000 rejected rows that were all fine. A timeout says nothing about the data (module 24), so let it pass.
- Giving up on the whole load at the first refused batch. One typo should cost one row, not the night's import.
- Losing the order of the rejected rows. Try the first half first, so the report reads in the order of the file.

**Check it:** `make test M=27 EX=3` &nbsp;·&nbsp; Windows: `.\course test 27 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · A table that does not fit in memory: `PagedReader.ForEachPageAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Read every row of a large table and hand the rows on, a page at a time, while other people keep
inserting and deleting. File: `Exercises/PagedReader.cs`.

**New ideas you will use**

- **Keyset paging**: `_fetchPageAfter(lastKey, _pageSize)` returns the next rows whose key is greater than `lastKey`, in key order.
- `_keyOf(row)` reads the key out of a row. You need the key of the **last** row of each page.
- `handlePage` is a function the caller gives you. `await handlePage(page)` before fetching the next page, so only one page is alive at a time.
- `while (true)` with `break`: a loop whose end is decided in the middle.

**A plan in plain words**

1. `lastKey = 0`, `total = 0`.
2. Loop: fetch the page after `lastKey`.
3. An empty page: `break`.
4. `await handlePage(page)`. Add its count to `total`. Set `lastKey` to the key of its last row.
5. If the page had fewer rows than `_pageSize`, it was the last: `break`.
6. Return `total`.

<details>
<summary>Hint 1</summary>

```csharp
lastKey = _keyOf(page[page.Count - 1]);
```

</details>

<details>
<summary>Hint 2</summary>

Both `break`s are needed. The first handles a table whose size is an exact multiple of the page
size (the last question returns nothing). The second saves a round trip in every other case.

</details>

**Common mistakes**

- Counting instead of remembering a key: `skip += pageSize`. That is offset paging with extra steps. Two tests delete and insert rows during the read.
- Collecting all pages in a list and handling them at the end. The whole table is in memory again.
- Assuming keys are 1, 2, 3 ... and computing the next key as `lastKey + pageSize`. Real keys have gaps.
- Starting the next fetch before the handler is finished, "to be faster". Now two pages are in memory, and a slow consumer cannot slow the reader down.

**Check it:** `make test M=27 EX=4` &nbsp;·&nbsp; Windows: `.\course test 27 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Remember it for five minutes: `TtlCache`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

The classic **cache-aside**: look in the cache; if the value is missing or too old, load it and
keep it for a fixed time. Plus the one method every cache needs: forget this key now. File:
`Exercises/TtlCache.cs`.

**New ideas you will use**

- A private `Entry` class (given) holding the value and its `ExpiresAt` time.
- `now < entry.ExpiresAt` means still good. At exactly `ExpiresAt` it is expired.
- **Two short locks instead of one long one**: look inside the lock, load *outside*, store inside.
- `Hits++` and `Misses++`: a cache you cannot measure is a cache you cannot tune.
- `_entries[key] = ...` adds or replaces. `_entries.Remove(key)` is fine for a key that is not there.

**A plan in plain words**

`GetOrAdd(key, load, now)`:

1. Lock. If there is an entry and it has not expired: count a hit, return its value.
2. Leave the lock. Call `load(key)`.
3. Lock again. Store a new entry that expires at `now + _timeToLive`. Count a miss.
4. Return the value.

`Invalidate(key)`: lock, remove.

<details>
<summary>Hint 1</summary>

```csharp
lock (_gate)
{
    Entry entry;
    if (_entries.TryGetValue(key, out entry) && now < entry.ExpiresAt)
    {
        Hits++;
        return entry.Value;
    }
}

var value = load(key);
```

</details>

<details>
<summary>Hint 2</summary>

Returning from inside a `lock` block is fine. The lock is released on the way out, as with `using`.

</details>

**Common mistakes**

- Calling `load` inside the lock. One slow load then blocks every caller of every key. The last test catches this with two threads.
- Extending the lifetime on every read. A value that is read often would then never expire, however wrong it has become. (That behaviour exists, as *sliding* expiration, and suits things like sessions. For copies of someone else's data use a fixed lifetime.)
- Caching the exception, or a default value, when the load fails. The next caller must get a fresh attempt.
- Refusing to cache `null`. "There is no such recipe" is an answer too, and without caching it every lookup of a wrong number goes to the database.
- No `Invalidate`, on the grounds that five minutes is short. The person who just saved a change and still sees the old value will disagree.

**Check it:** `make test M=27 EX=5` &nbsp;·&nbsp; Windows: `.\course test 27 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Old is better than nothing: `StaleOnErrorCache.GetAsync`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

A line needs the recipe for the product it is making. The recipe lives in the ERP, and the ERP
is down for maintenance tonight. A cache that says "expired, and I cannot reload" stops the
line. This one hands out the last value it knows, and says clearly that it is old. File:
`Exercises/StaleOnErrorCache.cs`.

**New ideas you will use**

- Two lifetimes: `_freshFor` (serve without asking, for example 5 minutes) and `_usableFor` (still acceptable in an emergency, for example 8 hours).
- The result is a `Cached<TValue>`: the value, a `CacheSource` (`Cache`, `Loaded` or `Stale`), and `LoadedAt`.
- An **exception filter**: `catch (Exception) when (condition)` catches only if the condition is true. Otherwise the exception continues as if there were no `catch`.
- Never `await` inside a `lock`. The compiler refuses it, for good reason. Take what you need out of the dictionary inside a short lock, then work with the local variable.

**A plan in plain words**

1. Inside a lock, look up the entry (it may be `null`).
2. If there is one and its age (`now - entry.LoadedAt`) is below `_freshFor`: return it with `CacheSource.Cache`.
3. `try`: `await load(key)`. Store the new value with `LoadedAt = now` (inside a lock). Return it with `CacheSource.Loaded`.
4. `catch (Exception) when` there is an entry and its age is below `_usableFor`: return the old value with `CacheSource.Stale` and its original `LoadedAt`.

<details>
<summary>Hint 1</summary>

```csharp
Entry entry;
lock (_gate)
{
    _entries.TryGetValue(key, out entry);
}
```

`TryGetValue` sets `entry` to `null` when the key is not there.

</details>

<details>
<summary>Hint 2</summary>

```csharp
catch (Exception) when (entry != null && now - entry.LoadedAt < _usableFor)
{
    return new Cached<TValue>(entry.Value, CacheSource.Stale, entry.LoadedAt);
}
```

</details>

**Common mistakes**

- Returning the stale value without saying so. The caller must be able to show "recipe as of 06:00" or to refuse a critical step. A plain `TValue` hides the most important fact.
- Updating `LoadedAt` when serving a stale value. The entry then looks fresh, nobody asks the ERP again for five minutes, and the value is never renewed while it keeps being served.
- No upper limit. An eight-hour-old recipe may be acceptable. A three-week-old one is a quality incident.
- Using this for everything. It suits master data that changes rarely. For anything where an old value causes a wrong booking, failing is the right behaviour.

**Check it:** `make test M=27 EX=6` &nbsp;·&nbsp; Windows: `.\course test 27 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Ask now, fetch once: `BatchLoader`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

Forty order lines each need their product. The code that handles one line knows nothing about
the other thirty-nine, so it cannot batch. Give it something to ask that answers later, and
fetch everything in one round trip. File: `Exercises/BatchLoader.cs`.

**New ideas you will use**

- `TaskCompletionSource<T>`: a task you complete by hand. `source.Task` is handed out now; later `source.SetResult(value)` or `source.SetException(error)` finishes it, and whoever awaits it continues.
- `_pending`: a dictionary from key to its `TaskCompletionSource`. One entry per **distinct** key.
- `_loadMany(keys)`: the one batched fetch. It returns a dictionary; keys that do not exist are simply missing from it.
- Copy and clear before you await: `new Dictionary<...>(_pending)`, then `_pending.Clear()`.
- `TrySetException`: like `SetException`, but harmless if the task is already finished.

**A plan in plain words**

`LoadAsync(key)`:

1. If the key is in `_pending`, return that entry's task.
2. Otherwise create a `TaskCompletionSource`, store it under the key, return its task.

`DispatchAsync()`:

1. Nothing pending: return.
2. Copy `_pending` to a local dictionary and clear `_pending`.
3. `try`: `await _loadMany(list of the keys)`.
4. For each waiting key: if the result has it, `SetResult`. If not, `SetException(new KeyNotFoundException(...))`.
5. `catch (Exception error)`: give `error` to every waiting task with `TrySetException`.

<details>
<summary>Hint 1</summary>

```csharp
TaskCompletionSource<TValue> source;
if (!_pending.TryGetValue(key, out source))
{
    source = new TaskCompletionSource<TValue>();
    _pending.Add(key, source);
}

return source.Task;
```

</details>

<details>
<summary>Hint 2</summary>

The calling code looks like this, and that shape is the whole point:

```csharp
var tasks = lines.Select(line => loader.LoadAsync(line.ProductId)).ToList();   // 40 questions, 0 round trips
await loader.DispatchAsync();                                                  // 1 round trip
var products = await Task.WhenAll(tasks);                                      // 40 answers
```

</details>

**Common mistakes**

- Fetching in `LoadAsync`. Then it is an ordinary lookup, and you have N round trips again.
- A list of pending keys instead of a dictionary. The same product asked for forty times is then fetched forty times in one query, and a list longer than 2,100 breaks the query.
- Clearing `_pending` after the await. A key asked for while the fetch is running is wiped without ever being fetched, and its task never completes. A caller that awaits it waits for ever.
- Letting a missing key fail the whole batch. One unknown product number should fail one task.
- Letting the exception from `_loadMany` escape and leaving the tasks unfinished. Thirty-nine callers then hang instead of seeing the error.
- One loader for the whole application. It would hand out yesterday's products for ever. A loader lives for one request or one job run.

**Check it:** `make test M=27 EX=7` &nbsp;·&nbsp; Windows: `.\course test 27 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

---

## Things a senior would point out

- **Count round trips before you optimise anything else.** Log the SQL (EF's logging, SQL
  Server Profiler or Extended Events, or a counter around your data access like the fake table
  here) and look at one request. Twelve queries is fine. Four hundred is the bug, and it is
  usually three lines to fix.
- **Lazy loading is where N+1 hides.** `order.Customer.Name` inside a loop looks like a
  property and is a query. In EF6 code bases this is the first thing to check. Load what you
  need up front with `Include`, a projection, or a loader.
- **A batch must be idempotent as a whole** (module 24). After a timeout you do not know whether
  it went in. Give rows a natural key and insert with "where not exists", or load into a staging
  table and merge, so that sending the batch again is harmless.
- **Pick batch sizes by measuring.** The curve is steep at first and then flat: 1 to 100 rows
  per trip is a huge gain, 1,000 to 10,000 often nothing, and very large batches hold locks
  longer and make retries expensive. A few thousand rows or a few megabytes is a sane start.
- **Micro-batching trades latency for throughput, so cap the wait.** Two seconds of delay is
  invisible on a trend chart and unacceptable for an alarm. Different data, different batcher
  settings, or no batcher at all for the alarm.
- **A buffer in memory is data you have not saved yet.** Flush on shutdown (`Flush()` exists for
  that), and decide what a crash may lose. If the answer is "nothing", the buffer belongs on
  disk: that is store-and-forward, in module 28.
- **Cache close to where the value is used, and as little as possible.** Cache the finished
  thing (the recipe as the line needs it), not raw rows. Put the lifetime and the invalidation
  rule in a comment beside it. A cache nobody can explain gets a "clear cache" button, and that
  button gets pressed in production.
- **Invalidation across servers needs a message.** In-process caches on three servers do not
  hear each other. Publish "recipe 7 changed" (module 25) and let each instance drop its entry,
  with the TTL as the fallback for the message that was missed.
- **Never cache per-user or security data under a shared key.** The classic leak is a cached
  response that contains one user's data and is served to the next.
- **Bound every cache.** A dictionary that only grows is a memory leak with a nice name.
  `MemoryCache` has size limits and eviction; a hand-written cache needs at least a maximum
  count.
- **Loaders have a lifetime of one unit of work.** Per request, per message, per job run. That
  also makes them a free per-request cache: the same key asked twice in one request is fetched
  once, and nothing can go stale beyond the request.

**Where next:** module 28 goes to the edge of the plant: live updates with SignalR, device
protocols such as MQTT and OPC UA, and buffering data when the link to the server is down.
