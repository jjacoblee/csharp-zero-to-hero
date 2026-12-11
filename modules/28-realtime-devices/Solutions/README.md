# Solutions explained · 28 · Real time and devices

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### TopicFilter.Matches

*Traced with the filter plant1/+/press7/# and the topic plant1/line3/press7/alarms/high*

![Line-by-line walkthrough of TopicFilter.Matches](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public static bool Matches(string filter, string topic)
{
    var filterLevels = filter.Split('/');
    var topicLevels = topic.Split('/');

    if (topic.StartsWith("$") && (filterLevels[0] == "+" || filterLevels[0] == "#")) return false;

    for (var i = 0; i < filterLevels.Length; i++)
    {
        if (filterLevels[i] == "#") return i == filterLevels.Length - 1;
        if (i >= topicLevels.Length) return false;
        if (filterLevels[i] != "+" && filterLevels[i] != topicLevels[i]) return false;
    }

    return filterLevels.Length == topicLevels.Length;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Cut the filter at every slash. | `[plant1, +, press7, #]` |
| 4 | And the topic. | `[plant1, line3, press7,`<br>` alarms, high]` |
| 6 | Only for the broker's own topics. This one does not start with a dollar sign. | `false: go on` |
| 8 | Walk the levels of the FILTER. | `i = 0` |
| 10 | Is this level the hash? | `plant1: no` |
| 11 | Does the topic still have a level here? | `0 >= 5: no, it has` |
| 12 | Not a plus, so the two must be equal. | `plant1 == plant1: go on` |
| 12 | Second round. The filter says plus: the first half is false, the topic level is not even looked at. | `i = 1`<br>`+ : anything goes` |
| 12 | Third round: an ordinary level again. | `i = 2`<br>`press7 == press7` |
| 10 | Fourth round. The hash. It decides the whole question, right here. | `i = 3`<br>`3 == 4 - 1`<br>`return true` |
| 15 | Only reached when there was no hash: then both must be equally long. | `not reached this time` |

**Why it is written this way**

- The loop runs over the *filter*, not the topic. The filter is the side with the rules; the topic is only data to hold against it.
- The `#` check is the first line in the loop, before anything reads `topicLevels[i]`. That is what makes `plant1/#` match the bare topic `plant1`: at index 1 the filter says `#` and returns true, although the topic has no level there.
- `return i == filterLevels.Length - 1` does two jobs. A hash at the end matches; a hash anywhere else makes the filter invalid, and the answer is false.
- The length check `i >= topicLevels.Length` comes before the comparison, so the code never reads past the end of the topic. A filter longer than the topic simply does not match.
- The last line catches the opposite case, a topic longer than the filter: `plant1/+` against `plant1/line3/press7` gets through the loop and fails here.
- `==` on strings compares ordinally in C#: exact characters, case included. That is what MQTT asks for.
- A real broker does not run this for every subscriber. It keeps the filters in a tree and walks it once per message. The rules are these.

## Exercise 2

### ModbusRtu.Crc16

*Traced with the first byte 0x01 of the request 01 03 00 00 00 01*

![Line-by-line walkthrough of ModbusRtu.Crc16](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static ushort Crc16(byte[] data, int count)
{
    ushort crc = 0xFFFF;

    for (var i = 0; i < count; i++)
    {
        crc ^= data[i];

        for (var bit = 0; bit < 8; bit++)
        {
            if ((crc & 1) != 0)
            {
                crc = (ushort)((crc >> 1) ^ 0xA001);
            }
            else
            {
                crc = (ushort)(crc >> 1);
            }
        }
    }

    return crc;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The start value: sixteen ones. | `crc = FFFF` |
| 7 | XOR the byte into the low half of crc. | `FFFF ^ 01`<br>`crc = FFFE` |
| 9 | Now eight rounds, one for each bit of that byte. | `bit = 0` |
| 11 | Look at the lowest bit BEFORE shifting. | `FFFE ends in 0` |
| 17 | It was 0: just shift right by one. | `crc = 7FFF` |
| 11 | Second round. | `7FFF ends in 1` |
| 13 | It was 1: shift, then XOR with the constant. | `3FFF ^ A001`<br>`crc = 9FFE` |
| 9 | Six more rounds finish this byte. | `crc = 807E` |
| 5 | The same for the other five bytes. | `after 6 bytes:`<br>`crc = 0A84` |
| 22 | On the wire it goes low byte first. | `84 0A` |

**Why it is written this way**

- This is the recipe from the Modbus specification, written as it is given there. Nobody derives it at work; you type it once, test it against frames from a manual, and never touch it again.
- `0xA001` is the constant that makes it *this* CRC. Other protocols use the same loop with another constant and another start value, so 'CRC-16' alone does not say which one.
- The casts `(ushort)(...)` are needed because C# does arithmetic in `int`. `crc >> 1` is an `int`; without the cast it would not fit back into the variable.
- `crc ^= data[i]` needs no cast: compound assignment includes one.
- `count` is a parameter instead of `data.Length`, so the caller can compute the CRC of the first six bytes of an eight-byte array without copying.
- A useful property for the receiver: run the CRC over a whole frame *including* its two CRC bytes, and the result is zero when the frame is intact.
- Fast implementations use a table of 256 precomputed values, one lookup per byte. At eight bytes per request on a 9,600 baud line, the loop is not what you are waiting for.

### ModbusRtu.BuildReadHoldingRegisters

*Traced with unit 1, start 100 (0x0064), count 2*

![Line-by-line walkthrough of ModbusRtu.BuildReadHoldingRegisters](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public static byte[] BuildReadHoldingRegisters(byte unit, ushort start, ushort count)
{
    if (count < 1 || count > 125) throw new ArgumentOutOfRangeException(nameof(count),
        "One request can read 1 to 125 registers.");

    var frame = new byte[8];
    frame[0] = unit;
    frame[1] = 0x03;
    frame[2] = (byte)(start >> 8);
    frame[3] = (byte)(start & 0xFF);
    frame[4] = (byte)(count >> 8);
    frame[5] = (byte)(count & 0xFF);

    var crc = Crc16(frame, 6);
    frame[6] = (byte)(crc & 0xFF);
    frame[7] = (byte)(crc >> 8);

    return frame;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The protocol's own limit for one request. | `2: fine` |
| 6 | Eight bytes, all zero. | `00 00 00 00`<br>`00 00 00 00` |
| 7 | Who. | `01` |
| 8 | What: read holding registers. | `01 03` |
| 9 | The high byte of the address first. | `0064 >> 8 = 00` |
| 10 | Then the low byte. | `0064 & FF = 64`<br>`01 03 00 64` |
| 11 | The count, the same way. | `01 03 00 64 00 02` |
| 14 | The checksum of the six bytes so far. | `crc = D485` |
| 15 | LOW byte first. The one exception. | `85` |
| 16 | Then the high byte. | `01 03 00 64`<br>`00 02 85 D4` |

**Why it is written this way**

- Every byte is placed by hand with a shift or a mask. That is deliberate: the code then says exactly what is on the wire, on every computer, and reads like the table in the device manual.
- `BitConverter.GetBytes(start)` would give the bytes in the order of the computer it runs on, which on a PC is low byte first. For the address that is the wrong way round.
- Address and count are high byte first, the CRC is low byte first. It is an accident of history, it is in the specification, and a frame with the CRC bytes swapped gets no answer at all.
- The limit of 125 registers comes from the size of one frame (at most 256 bytes). Checking it here gives a clear exception with a parameter name, instead of a silent device.
- The method returns bytes and sends nothing. The serial port, the timeout and the retry are somebody else's job, which is why this can be tested without a device.
- A classic trap that code cannot fix: manuals number registers from 1 (or as 40001) while the protocol counts from 0. 'Register 40101' is usually address 100. If every value looks like its neighbour's, you are off by one.

## Exercise 3

### ModbusResponse.ParseRegisters

*Traced with the answer 03 04 42 A3 00 00 and expectedCount 2*

![Line-by-line walkthrough of ModbusResponse.ParseRegisters](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public static ushort[] ParseRegisters(byte[] pdu, int expectedCount)
{
    if (pdu == null || pdu.Length < 2) throw new ModbusFrameException("The answer is too short.");
    if (pdu[0] == 0x83) throw new ModbusException(pdu[1]);
    if (pdu[0] != 0x03) throw new ModbusFrameException("Expected function 3, got " + pdu[0] + ".");

    if (pdu[1] != expectedCount * 2 || pdu.Length != 2 + pdu[1])
    {
        throw new ModbusFrameException("Expected " + expectedCount + " registers,
            but the answer has another size.");
    }

    var registers = new ushort[expectedCount];
    for (var i = 0; i < expectedCount; i++)
    {
        registers[i] = (ushort)((pdu[2 + 2 * i] << 8) | pdu[3 + 2 * i]);
    }

    return registers;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Is there enough to look at all? | `6 bytes: yes` |
| 4 | Did the device refuse? | `pdu[0] = 03: no` |
| 5 | Is it an answer to OUR question? | `03: yes` |
| 7 | Does the size fit what was asked, and what arrived? | `04 == 2 x 2`<br>`6 == 2 + 4` |
| 13 |  | `[0, 0]` |
| 16 | Register 0: high byte at index 2, shifted up, OR the low byte at index 3. | `42 << 8 = 4200`<br>`&#124; A3 = 42A3` |
| 16 | Register 1: indexes 4 and 5. | `0000` |
| 19 |  | `[0x42A3, 0x0000]` |

**Why it is written this way**

- Four checks before a single register is read. After them, every index in the loop is known to exist, so the loop cannot throw.
- The order of the checks matters. `0x83` is tested before 'not `0x03`', otherwise a refusal would be reported as a broken frame and the reason would be lost.
- Two exception types for two different situations. `ModbusException`: the device is fine and says no, and its code tells you what to fix. `ModbusFrameException`: the bytes are not an answer, and trying again may help. A caller with retry logic (module 24) needs to tell them apart.
- Both sizes are checked: the length byte against what was asked for, and the real length against the length byte. A device that answers with fewer registers and a frame that was cut off are different faults, and both must stop here.
- `(pdu[i] << 8) | pdu[i + 1]` is the reverse of exercise 2. The byte is widened to `int` before the shift, so nothing is lost, and the cast brings the result back to 16 bits.
- The method takes the PDU, not the whole serial frame. The same code then serves Modbus RTU and Modbus TCP, which differ only in what is wrapped around the PDU.

### ModbusResponse.ToSingle

*Traced with the registers 0x42A3 and 0x0000, high word first*

![Line-by-line walkthrough of ModbusResponse.ToSingle](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
public static float ToSingle(ushort first, ushort second, WordOrder order)
{
    var high = order == WordOrder.HighWordFirst ? first : second;
    var low = order == WordOrder.HighWordFirst ? second : first;

    var bits = ((uint)high << 16) | low;
    return BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Which of the two is the upper half? | `high = 42A3` |
| 4 |  | `low = 0000` |
| 6 | Widen to 32 bits, shift the high word up, put the low word beside it. | `bits = 42A30000` |
| 7 | The four bytes of that number, in this computer's order. | `00 00 A3 42` |
| 7 | Read the same four bytes as a float. | `81.5` |

**Why it is written this way**

- The word order is a parameter because it is not a property of Modbus. The protocol only defines 16-bit registers; how a vendor spreads 32 bits over two of them is in their manual, and both orders are common.
- `(uint)high << 16`: the cast comes first. Without it the shift happens in a signed `int`, and every value whose top bit is set, which is every negative float, would be mangled by the sign.
- `GetBytes` followed by `ToSingle` is a reinterpretation, not a conversion. `(float)bits` would turn the integer 1,117,978,624 into the float 1.1 billion. Here the bits stay as they are and only their meaning changes.
- Both calls use the computer's own byte order, one writing and one reading, so it cancels out. This is the safe way to use `BitConverter` in protocol code: never on bytes that came from the wire.
- On modern .NET, `BitConverter.Int32BitsToSingle` does the same in one step without an array. On .NET Framework this pair is the way.
- A wrong word order raises no error. Test it once against a value you can read on the machine's own display.

## Exercise 4

### ReportByException.ShouldReport

*Traced with deadband 0.5 and maximum silence 60 s; readings 20.0, 20.2, 20.6*

![Line-by-line walkthrough of ReportByException.ShouldReport](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public bool ShouldReport(double value, DateTime now)
{
    var report = !_hasReported
        || Math.Abs(value - _lastReported) >= _deadband
        || now - _lastReportedAt >= _maxSilence;

    if (report)
    {
        _hasReported = true;
        _lastReported = value;
        _lastReportedAt = now;
    }

    return report;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | First reading ever. The first condition is true, and &#124;&#124; looks no further. | `value = 20.0`<br>`report = true` |
| 9 | Remember that a report exists, |  |
| 10 | its value, | `_lastReported = 20.0` |
| 11 | and its time. | `06:00:00` |
| 4 | One second later: 20.2. How far from the last REPORT? | `&#124;20.2 - 20.0&#124; = 0.2`<br>`0.2 >= 0.5: no` |
| 5 | And how long ago was it? | `1 s >= 60 s: no`<br>`report = false` |
| 14 | Nothing is remembered. The reference stays 20.0. | `false` |
| 4 | Next reading: 20.6. Only 0.4 above the previous READING, but: | `&#124;20.6 - 20.0&#124; = 0.6`<br>`0.6 >= 0.5: yes` |
| 10 | Reported. The band now sits around 20.6. | `_lastReported = 20.6` |

**Why it is written this way**

- The comparison is against the last *reported* value, and the fields change only inside `if (report)`. That one decision is what catches slow drift: small steps add up against a reference that stays put.
- `Math.Abs` makes a fall count the same as a rise.
- `>=` on both limits: a change of exactly the deadband is reported, and a silence of exactly the maximum is broken. Whichever way you choose, choose it on purpose and write a test for the edge.
- The three conditions are joined with `||`, which stops at the first true one. Before the first report the two fields hold nothing meaningful, and they are never looked at.
- The maximum silence turns 'no news' into information. A subscriber that hears nothing for longer than that knows the source is gone, which is exactly what exercise 7 measures.
- `now` comes in as a parameter. The class can be tested for an hour of readings in a millisecond, and it uses whatever clock the caller trusts.
- The deadband belongs to the signal: half a degree for an oven, a hundredth of a millimetre for a gauge. Make it configuration per tag, not a constant in code.

## Exercise 5

### StoreAndForward.Record

*Traced with capacity 3 and a store that already holds the samples 1, 2, 3*

![Line-by-line walkthrough of StoreAndForward.Record](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public void Record(Sample sample)
{
    if (_store.Count >= _capacity)
    {
        _store.RemoveOldest(1);
        Dropped++;
    }

    _store.Append(sample);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Is there room? | `3 >= 3: full` |
| 5 | No. The oldest sample makes way. | `store = [2, 3]` |
| 6 | And the loss is counted. | `Dropped = 1` |
| 9 | Then the new sample is stored, as always. | `store = [2, 3, 4]` |

**Why it is written this way**

- `Record` does not know that a server exists. It cannot be slow because the network is slow, and it cannot fail because the network is down. That separation is the whole design.
- There is one path, not two. Code that sends directly 'when the link is up' and buffers otherwise has to get the switch between the two right, and lets new samples overtake old ones when the link returns.
- A buffer without a limit only moves the failure to the day the disk is full, when the machine stops recording anything at all.
- Dropping the oldest keeps the most recent picture, which suits live values. For some data the opposite is right: keep the history and refuse new samples. It is a decision about the business, so it should be visible, like here, and not an accident.
- `Dropped` is the honest part. A gap that is counted can be shown on a dashboard and explained in a report. A gap nobody knows about becomes a wrong number that somebody trusts.

### StoreAndForward.FlushAsync

*Traced with five waiting samples, batch size 2, and a link that breaks after two sends*

![Line-by-line walkthrough of StoreAndForward.FlushAsync](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
public async Task<int> FlushAsync(Func<IReadOnlyList<Sample>, Task> send, int batchSize)
{
    var delivered = 0;

    while (true)
    {
        var batch = _store.Peek(batchSize);
        if (batch.Count == 0) break;

        try
        {
            await send(batch).ConfigureAwait(false);
        }
        catch (IOException)
        {
            break;
        }

        _store.RemoveOldest(batch.Count);
        delivered += batch.Count;
    }

    return delivered;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 7 | Look at the two oldest. They stay in the store. | `batch = [1, 2]`<br>`store = [1, 2, 3, 4, 5]` |
| 8 | Anything there? | `2: go on` |
| 12 | Send, and wait for the server's confirmation. | `the server has 1, 2` |
| 19 | It returned without an exception. NOW they may go. | `store = [3, 4, 5]` |
| 20 |  | `delivered = 2` |
| 7 | Second round: sent, confirmed, removed. | `batch = [3, 4]`<br>`delivered = 4` |
| 7 | Third round. | `batch = [5]` |
| 12 | This time the link is gone. The await throws. | `IOException` |
| 14 | Caught. Leave the loop. The line that removes is never reached. | `store = [5]` |
| 23 | The next timer tick starts again at sample 5. | `4` |

**Why it is written this way**

- Peek, send, remove, in that order. Whatever happens between those steps, a crash, a power cut, an exception, the sample is still in the store. The worst outcome is that it is sent twice.
- Sent twice is the price, and it is real: when the server stored the batch and only the confirmation was lost, the batch goes out again. This is at-least-once delivery (module 25), and the server deals with it by using tag and time as an idempotency key (module 24).
- Only `IOException` is caught. It means 'the link', and waiting is the right reaction. Any other exception is a defect in the sender or the data, and swallowing it would turn a bug into a buffer that silently fills for ever.
- `break`, not retry. The method is called on a timer, so the retry already exists, with a pause built in. A second loop in here would hammer a dead link.
- The removal is after the `try` block, not inside it. If `RemoveOldest` itself failed, that must not be mistaken for a broken link.
- Oldest first, in batches. Order is preserved for the server, and a night's backlog goes out in sensible pieces (module 27) instead of one giant request or ten thousand small ones.
- `ConfigureAwait(false)`: this is library code with no user interface to return to (module 22).

## Exercise 6

### LineHub.Join

*Traced with screen c1 joining line-3 as its first member*

![Line-by-line walkthrough of LineHub.Join](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public void Join(IClientConnection client, string group)
{
    lock (_gate)
    {
        Dictionary<string, IClientConnection> members;
        if (!_groups.TryGetValue(group, out members))
        {
            members = new Dictionary<string, IClientConnection>();
            _groups[group] = members;
        }

        members[client.Id] = client;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Joins, disconnects and publishes come from many threads. One at a time in here. |  |
| 6 | Does this group exist yet? | `line-3: no` |
| 8 | Then it is created now, | `members = { }` |
| 9 | and registered under its name. | `line-3 -> { }` |
| 12 | Store the connection under its id. | `line-3 -> { c1 }` |

**Why it is written this way**

- Groups are not declared anywhere. A group exists from the moment its first member joins, which is how SignalR behaves too.
- `members[client.Id] = client` and not `members.Add(...)`. A screen that reconnects, or a page that calls 'watch' twice, joins again. With the indexer that is harmless; with `Add` it would throw.
- The inner collection is a dictionary by connection id, so that `Disconnect` can remove a connection without searching, and a connection cannot be in a group twice.
- Everything is under one lock. A plain `Dictionary` is not safe for use from several threads, and 'look up, create if missing, add' must happen as one step. A `ConcurrentDictionary` would protect each call but not the three together.
- Nothing slow happens inside the lock: two dictionary operations. That is the rule that keeps a single lock from becoming a bottleneck.

### LineHub.PublishAsync

*Traced with line-3 = { A, B (closed tab), C } and the message 'tick'*

![Line-by-line walkthrough of LineHub.PublishAsync](../media/sol6c.gif)

<sub>[Open as a video](../media/sol6c.mp4) to pause on any step.</sub>

```csharp
public async Task<int> PublishAsync(string group, string message)
{
    List<IClientConnection> targets;
    lock (_gate)
    {
        Dictionary<string, IClientConnection> members;
        if (!_groups.TryGetValue(group, out members)) return 0;
        targets = members.Values.ToList();
    }

    var sends = targets.Select(client => SendOrDropAsync(client, message));
    var results = await Task.WhenAll(sends).ConfigureAwait(false);
    return results.Count(delivered => delivered);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Declared outside the lock, so that it is still there afterwards. |  |
| 4 | Take the lock, briefly. |  |
| 7 | Is there such a group? | `line-3: yes` |
| 8 | A COPY of the members. The lock is released on the next line. | `targets = [A, B, C]` |
| 11 | Outside the lock: describe one send per target. LINQ is lazy, nothing runs yet. | `sends: A, B, C` |
| 12 | This starts all three, and waits for them together. | `results =`<br>`[true, false, true]` |
| 13 |  | `returns 2` |

**Why it is written this way**

- Copy under the lock, send outside it. The copy is a snapshot that nobody else can change, so the loop over it is safe. The network traffic, which can take seconds, happens while other threads are free to join and disconnect.
- C# refuses to compile an `await` inside a `lock`, for exactly this reason: a lock held across a wait blocks every other thread for as long as the slowest client takes.
- `Select` is lazy (module 03): the sends start when `WhenAll` walks through the sequence, one right after the other without waiting, so all of them are in flight together. The total time is that of the slowest screen, not the sum of all screens.
- `Task.WhenAll` on tasks that return `bool` gives a `bool[]`. Because `SendOrDropAsync` never throws, `WhenAll` cannot fail either, and one dead connection costs one `false` in that array.
- A member that joins after the copy was taken misses this message. That is unavoidable in any design, and it is the reason a screen loads the current state after joining instead of relying on pushes alone.
- For a group nobody joined the answer is 0, not an exception. Publishing must not care whether anybody is looking.

### LineHub.SendOrDropAsync

*Traced with client B, whose browser tab was closed*

![Line-by-line walkthrough of LineHub.SendOrDropAsync](../media/sol6d.gif)

<sub>[Open as a video](../media/sol6d.mp4) to pause on any step.</sub>

```csharp
private async Task<bool> SendOrDropAsync(IClientConnection client, string message)
{
    try
    {
        await client.SendAsync(message).ConfigureAwait(false);
        return true;
    }
    catch (Exception)
    {
        Disconnect(client.Id);
        return false;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Try to send. | `B: throws IOException` |
| 8 | Any failure to send ends up here. |  |
| 10 | This connection is dead. Take it out of every group. | `line-3 = { A, C }` |
| 11 | Tell the caller: not delivered. No exception leaves. | `false` |
| 6 | For A and C the send simply works. | `true` |

**Why it is written this way**

- This small method is a firewall. Whatever goes wrong with one connection stays with that connection, and comes out as a plain `false`.
- `catch (Exception)` is right here, although exercise 5 insisted on catching only `IOException`. The difference: there, an unknown error had to stay visible. Here, the policy for *every* send failure is the same, drop that connection, and the failure is still reported through the return value.
- `Disconnect` takes the lock itself. That is safe because this method runs outside the lock; `PublishAsync` released it before starting the sends.
- Removing the dead connection at once means the next publish does not try it again. Without that, every message would wait for the same timeout on the same closed tab.
- In real SignalR the framework does this for you and calls `OnDisconnectedAsync` (`OnDisconnected` in SignalR 2) on your hub. What stays your job is the same idea one level up: one bad consumer must not hurt the others.

## Exercise 7

### DeviceMonitor.StatusOf

*Traced with stale after 30 s, offline after 120 s; press7 last seen at 06:00:00, now 06:00:45*

![Line-by-line walkthrough of DeviceMonitor.StatusOf](../media/sol7b.gif)

<sub>[Open as a video](../media/sol7b.mp4) to pause on any step.</sub>

```csharp
public DeviceStatus StatusOf(string deviceId, DateTime now)
{
    DateTime seen;
    if (!_lastSeen.TryGetValue(deviceId, out seen)) return DeviceStatus.Unknown;

    var silence = now - seen;
    if (silence < _staleAfter) return DeviceStatus.Online;
    if (silence < _offlineAfter) return DeviceStatus.Stale;
    return DeviceStatus.Offline;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Was this device ever heard from? | `seen = 06:00:00` |
| 6 | How long has it been quiet? | `silence = 45 s` |
| 7 |  | `45 s < 30 s: no` |
| 8 |  | `45 s < 120 s: yes`<br>`return Stale` |
| 9 | Reached when both comparisons fail. | `at 06:02:00 and later` |

**Why it is written this way**

- The status is computed from two facts, 'last seen' and 'now'. It is not a field that somebody has to keep up to date, so it cannot be out of date.
- This matters because going silent is not an event. Nothing calls your code when a cable is pulled. Only a question asked later, 'how long has it been?', can find out.
- `Unknown` is its own answer. A device that was never heard from is different from one that was there and left, and a screen should show the difference.
- The comparisons run from the shortest limit to the longest and return early, so each line only has to state its upper bound.
- `Stale` is the useful middle. It says 'the value is probably still right, but do not bet on it', which is what an operator needs to know before acting on a number.
- `now` is a parameter again. And it is the receiver's clock on both sides of the subtraction: 'last seen' is when *we* got the message, not the timestamp the device wrote into it. Device clocks are wrong more often than you would like.

### DeviceMonitor.TakeChanges

*Traced with press7, announced as Online, and now silent for 45 seconds*

![Line-by-line walkthrough of DeviceMonitor.TakeChanges](../media/sol7c.gif)

<sub>[Open as a video](../media/sol7c.mp4) to pause on any step.</sub>

```csharp
public List<StatusChange> TakeChanges(DateTime now)
{
    var changes = new List<StatusChange>();

    foreach (var deviceId in _lastSeen.Keys)
    {
        var current = StatusOf(deviceId, now);

        DeviceStatus announced;
        if (!_announced.TryGetValue(deviceId, out announced)) announced = DeviceStatus.Unknown;

        if (current != announced)
        {
            changes.Add(new StatusChange(deviceId, announced, current));
            _announced[deviceId] = current;
        }
    }

    return changes;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 |  | `changes = []` |
| 5 | Every device that was ever seen, in the order of the ids. | `deviceId = press7` |
| 7 | What is it now? | `current = Stale` |
| 10 | What did we last tell the world? | `announced = Online` |
| 12 | Different? | `Stale != Online: yes` |
| 14 | That is news: from where, to where. | `[press7: Online -> Stale]` |
| 15 | Remember that it has been said. | `announced = Stale` |
| 12 | The next timer tick, ten seconds later: still Stale. | `Stale != Stale: no`<br>`nothing added` |
| 19 |  | `[] on that tick` |

**Why it is written this way**

- Two dictionaries with two meanings: `_lastSeen` holds what is true, `_announced` holds what has been said. A change is the difference between them. This pattern is called edge detection, and it turns a state into events.
- Updating `_announced` in the same step as adding the change is what makes each change appear once. Forget it, and every tick repeats the news.
- The method reuses `StatusOf`. There is one place that knows how silence becomes a status.
- A device with no entry in `_announced` counts as `Unknown`, so its first message produces 'Unknown to Online' without a special case.
- If the timer misses a step, for instance because the service was paused, the change still reads correctly: 'Online to Offline'. It reports where the world was told the device is, and where it is now.
- `_lastSeen` is a `SortedDictionary`, so the changes come out in a fixed order. That makes tests stable and logs comparable.
- The class has no lock. In production `Seen` is called from the message handler and `TakeChanges` from a timer, on different threads, so both go under one lock, as in exercise 6. It is left out here to keep the idea in view.
- The caller pushes the returned changes to the screens (exercise 6) and may write them to a table. A list of when each machine went offline and came back is often the most-read report in the plant.
