from lib import *


class S28E1(Sol):
    title = "28 · Solution 1 · TopicFilter.Matches"
    goal = "Traced with the filter plant1/+/press7/# and the topic plant1/line3/press7/alarms/high"
    module, anchor = "28", "public static bool Matches"
    steps = [
        ("filter.Split('/')", "Cut the filter at every slash.", "[plant1, +, press7, #]"),
        ("topic.Split('/')", "And the topic.", "[plant1, line3, press7,\n alarms, high]"),
        ("topic.StartsWith(\"$\")", "Only for the broker's own topics. This one does not start with a dollar sign.", "false: go on"),
        ("for (var i = 0", "Walk the levels of the FILTER.", "i = 0"),
        ("filterLevels[i] == \"#\"", "Is this level the hash?", "plant1: no"),
        ("i >= topicLevels.Length", "Does the topic still have a level here?", "0 >= 5: no, it has"),
        ("filterLevels[i] != \"+\" &&", "Not a plus, so the two must be equal.", "plant1 == plant1: go on"),
        ("filterLevels[i] != \"+\" &&", "Second round. The filter says plus: the first half is false, the topic level is not even looked at.", "i = 1\n+ : anything goes"),
        ("filterLevels[i] != \"+\" &&", "Third round: an ordinary level again.", "i = 2\npress7 == press7"),
        ("filterLevels[i] == \"#\"", "Fourth round. The hash. It decides the whole question, right here.", "i = 3\n3 == 4 - 1\nreturn true"),
        ("return filterLevels.Length == topicLevels.Length", "Only reached when there was no hash: then both must be equally long.", "not reached this time"),
    ]
    why = [
        "The loop runs over the *filter*, not the topic. The filter is the side with the rules; the topic is only data to hold against it.",
        "The `#` check is the first line in the loop, before anything reads `topicLevels[i]`. That is what makes `plant1/#` match the bare topic `plant1`: at index 1 the filter says `#` and returns true, although the topic has no level there.",
        "`return i == filterLevels.Length - 1` does two jobs. A hash at the end matches; a hash anywhere else makes the filter invalid, and the answer is false.",
        "The length check `i >= topicLevels.Length` comes before the comparison, so the code never reads past the end of the topic. A filter longer than the topic simply does not match.",
        "The last line catches the opposite case, a topic longer than the filter: `plant1/+` against `plant1/line3/press7` gets through the loop and fails here.",
        "`==` on strings compares ordinally in C#: exact characters, case included. That is what MQTT asks for.",
        "A real broker does not run this for every subscriber. It keeps the filters in a tree and walks it once per message. The rules are these.",
    ]


class S28E2a(Sol):
    title = "28 · Solution 2a · ModbusRtu.Crc16"
    goal = "Traced with the first byte 0x01 of the request 01 03 00 00 00 01"
    module, anchor = "28", "public static ushort Crc16"
    steps = [
        ("ushort crc = 0xFFFF", "The start value: sixteen ones.", "crc = FFFF"),
        ("crc ^= data[i]", "XOR the byte into the low half of crc.", "FFFF ^ 01\ncrc = FFFE"),
        ("for (var bit = 0", "Now eight rounds, one for each bit of that byte.", "bit = 0"),
        ("(crc & 1) != 0", "Look at the lowest bit BEFORE shifting.", "FFFE ends in 0"),
        ("crc = (ushort)(crc >> 1);", "It was 0: just shift right by one.", "crc = 7FFF"),
        ("(crc & 1) != 0", "Second round.", "7FFF ends in 1"),
        ("(crc >> 1) ^ 0xA001", "It was 1: shift, then XOR with the constant.", "3FFF ^ A001\ncrc = 9FFE"),
        ("for (var bit = 0", "Six more rounds finish this byte.", "crc = 807E"),
        ("for (var i = 0", "The same for the other five bytes.", "after 6 bytes:\ncrc = 0A84"),
        ("return crc", "On the wire it goes low byte first.", "84 0A"),
    ]
    why = [
        "This is the recipe from the Modbus specification, written as it is given there. Nobody derives it at work; you type it once, test it against frames from a manual, and never touch it again.",
        "`0xA001` is the constant that makes it *this* CRC. Other protocols use the same loop with another constant and another start value, so 'CRC-16' alone does not say which one.",
        "The casts `(ushort)(...)` are needed because C# does arithmetic in `int`. `crc >> 1` is an `int`; without the cast it would not fit back into the variable.",
        "`crc ^= data[i]` needs no cast: compound assignment includes one.",
        "`count` is a parameter instead of `data.Length`, so the caller can compute the CRC of the first six bytes of an eight-byte array without copying.",
        "A useful property for the receiver: run the CRC over a whole frame *including* its two CRC bytes, and the result is zero when the frame is intact.",
        "Fast implementations use a table of 256 precomputed values, one lookup per byte. At eight bytes per request on a 9,600 baud line, the loop is not what you are waiting for.",
    ]


class S28E2b(Sol):
    title = "28 · Solution 2b · ModbusRtu.BuildReadHoldingRegisters"
    goal = "Traced with unit 1, start 100 (0x0064), count 2"
    module, anchor = "28", "public static byte[] BuildReadHoldingRegisters"
    steps = [
        ("count < 1 || count > 125", "The protocol's own limit for one request.", "2: fine"),
        ("new byte[8]", "Eight bytes, all zero.", "00 00 00 00\n00 00 00 00"),
        ("frame[0] = unit", "Who.", "01"),
        ("frame[1] = 0x03", "What: read holding registers.", "01 03"),
        ("(byte)(start >> 8)", "The high byte of the address first.", "0064 >> 8 = 00"),
        ("(byte)(start & 0xFF)", "Then the low byte.", "0064 & FF = 64\n01 03 00 64"),
        ("(byte)(count >> 8)", "The count, the same way.", "01 03 00 64 00 02"),
        ("Crc16(frame, 6)", "The checksum of the six bytes so far.", "crc = D485"),
        ("frame[6] = (byte)(crc & 0xFF)", "LOW byte first. The one exception.", "85"),
        ("frame[7] = (byte)(crc >> 8)", "Then the high byte.", "01 03 00 64\n00 02 85 D4"),
    ]
    why = [
        "Every byte is placed by hand with a shift or a mask. That is deliberate: the code then says exactly what is on the wire, on every computer, and reads like the table in the device manual.",
        "`BitConverter.GetBytes(start)` would give the bytes in the order of the computer it runs on, which on a PC is low byte first. For the address that is the wrong way round.",
        "Address and count are high byte first, the CRC is low byte first. It is an accident of history, it is in the specification, and a frame with the CRC bytes swapped gets no answer at all.",
        "The limit of 125 registers comes from the size of one frame (at most 256 bytes). Checking it here gives a clear exception with a parameter name, instead of a silent device.",
        "The method returns bytes and sends nothing. The serial port, the timeout and the retry are somebody else's job, which is why this can be tested without a device.",
        "A classic trap that code cannot fix: manuals number registers from 1 (or as 40001) while the protocol counts from 0. 'Register 40101' is usually address 100. If every value looks like its neighbour's, you are off by one.",
    ]


class S28E3a(Sol):
    title = "28 · Solution 3a · ModbusResponse.ParseRegisters"
    goal = "Traced with the answer 03 04 42 A3 00 00 and expectedCount 2"
    module, anchor = "28", "public static ushort[] ParseRegisters"
    steps = [
        ("pdu == null || pdu.Length < 2", "Is there enough to look at all?", "6 bytes: yes"),
        ("pdu[0] == 0x83", "Did the device refuse?", "pdu[0] = 03: no"),
        ("pdu[0] != 0x03", "Is it an answer to OUR question?", "03: yes"),
        ("pdu[1] != expectedCount * 2", "Does the size fit what was asked, and what arrived?", "04 == 2 x 2\n6 == 2 + 4"),
        ("new ushort[expectedCount]", "", "[0, 0]"),
        ("pdu[2 + 2 * i] << 8", "Register 0: high byte at index 2, shifted up, OR the low byte at index 3.", "42 << 8 = 4200\n| A3 = 42A3"),
        ("pdu[2 + 2 * i] << 8", "Register 1: indexes 4 and 5.", "0000"),
        ("return registers", "", "[0x42A3, 0x0000]"),
    ]
    why = [
        "Four checks before a single register is read. After them, every index in the loop is known to exist, so the loop cannot throw.",
        "The order of the checks matters. `0x83` is tested before 'not `0x03`', otherwise a refusal would be reported as a broken frame and the reason would be lost.",
        "Two exception types for two different situations. `ModbusException`: the device is fine and says no, and its code tells you what to fix. `ModbusFrameException`: the bytes are not an answer, and trying again may help. A caller with retry logic (module 24) needs to tell them apart.",
        "Both sizes are checked: the length byte against what was asked for, and the real length against the length byte. A device that answers with fewer registers and a frame that was cut off are different faults, and both must stop here.",
        "`(pdu[i] << 8) | pdu[i + 1]` is the reverse of exercise 2. The byte is widened to `int` before the shift, so nothing is lost, and the cast brings the result back to 16 bits.",
        "The method takes the PDU, not the whole serial frame. The same code then serves Modbus RTU and Modbus TCP, which differ only in what is wrapped around the PDU.",
    ]


class S28E3b(Sol):
    title = "28 · Solution 3b · ModbusResponse.ToSingle"
    goal = "Traced with the registers 0x42A3 and 0x0000, high word first"
    module, anchor = "28", "public static float ToSingle"
    steps = [
        ("var high =", "Which of the two is the upper half?", "high = 42A3"),
        ("var low =", "", "low = 0000"),
        ("((uint)high << 16) | low", "Widen to 32 bits, shift the high word up, put the low word beside it.", "bits = 42A30000"),
        ("BitConverter.GetBytes(bits)", "The four bytes of that number, in this computer's order.", "00 00 A3 42"),
        ("BitConverter.ToSingle(", "Read the same four bytes as a float.", "81.5"),
    ]
    why = [
        "The word order is a parameter because it is not a property of Modbus. The protocol only defines 16-bit registers; how a vendor spreads 32 bits over two of them is in their manual, and both orders are common.",
        "`(uint)high << 16`: the cast comes first. Without it the shift happens in a signed `int`, and every value whose top bit is set, which is every negative float, would be mangled by the sign.",
        "`GetBytes` followed by `ToSingle` is a reinterpretation, not a conversion. `(float)bits` would turn the integer 1,117,978,624 into the float 1.1 billion. Here the bits stay as they are and only their meaning changes.",
        "Both calls use the computer's own byte order, one writing and one reading, so it cancels out. This is the safe way to use `BitConverter` in protocol code: never on bytes that came from the wire.",
        "On modern .NET, `BitConverter.Int32BitsToSingle` does the same in one step without an array. On .NET Framework this pair is the way.",
        "A wrong word order raises no error. Test it once against a value you can read on the machine's own display.",
    ]


class S28E4(Sol):
    title = "28 · Solution 4 · ReportByException.ShouldReport"
    goal = "Traced with deadband 0.5 and maximum silence 60 s; readings 20.0, 20.2, 20.6"
    module, anchor = "28", "public bool ShouldReport"
    steps = [
        ("!_hasReported", "First reading ever. The first condition is true, and || looks no further.", "value = 20.0\nreport = true"),
        ("_hasReported = true", "Remember that a report exists,", ""),
        ("_lastReported = value", "its value,", "_lastReported = 20.0"),
        ("_lastReportedAt = now", "and its time.", "06:00:00"),
        ("Math.Abs(value - _lastReported) >= _deadband", "One second later: 20.2. How far from the last REPORT?", "|20.2 - 20.0| = 0.2\n0.2 >= 0.5: no"),
        ("now - _lastReportedAt >= _maxSilence", "And how long ago was it?", "1 s >= 60 s: no\nreport = false"),
        ("return report", "Nothing is remembered. The reference stays 20.0.", "false"),
        ("Math.Abs(value - _lastReported) >= _deadband", "Next reading: 20.6. Only 0.4 above the previous READING, but:", "|20.6 - 20.0| = 0.6\n0.6 >= 0.5: yes"),
        ("_lastReported = value", "Reported. The band now sits around 20.6.", "_lastReported = 20.6"),
    ]
    why = [
        "The comparison is against the last *reported* value, and the fields change only inside `if (report)`. That one decision is what catches slow drift: small steps add up against a reference that stays put.",
        "`Math.Abs` makes a fall count the same as a rise.",
        "`>=` on both limits: a change of exactly the deadband is reported, and a silence of exactly the maximum is broken. Whichever way you choose, choose it on purpose and write a test for the edge.",
        "The three conditions are joined with `||`, which stops at the first true one. Before the first report the two fields hold nothing meaningful, and they are never looked at.",
        "The maximum silence turns 'no news' into information. A subscriber that hears nothing for longer than that knows the source is gone, which is exactly what exercise 7 measures.",
        "`now` comes in as a parameter. The class can be tested for an hour of readings in a millisecond, and it uses whatever clock the caller trusts.",
        "The deadband belongs to the signal: half a degree for an oven, a hundredth of a millimetre for a gauge. Make it configuration per tag, not a constant in code.",
    ]


class S28E5a(Sol):
    title = "28 · Solution 5a · StoreAndForward.Record"
    goal = "Traced with capacity 3 and a store that already holds the samples 1, 2, 3"
    module, anchor = "28", "public void Record"
    steps = [
        ("_store.Count >= _capacity", "Is there room?", "3 >= 3: full"),
        ("_store.RemoveOldest(1)", "No. The oldest sample makes way.", "store = [2, 3]"),
        ("Dropped++", "And the loss is counted.", "Dropped = 1"),
        ("_store.Append(sample)", "Then the new sample is stored, as always.", "store = [2, 3, 4]"),
    ]
    why = [
        "`Record` does not know that a server exists. It cannot be slow because the network is slow, and it cannot fail because the network is down. That separation is the whole design.",
        "There is one path, not two. Code that sends directly 'when the link is up' and buffers otherwise has to get the switch between the two right, and lets new samples overtake old ones when the link returns.",
        "A buffer without a limit only moves the failure to the day the disk is full, when the machine stops recording anything at all.",
        "Dropping the oldest keeps the most recent picture, which suits live values. For some data the opposite is right: keep the history and refuse new samples. It is a decision about the business, so it should be visible, like here, and not an accident.",
        "`Dropped` is the honest part. A gap that is counted can be shown on a dashboard and explained in a report. A gap nobody knows about becomes a wrong number that somebody trusts.",
    ]


class S28E5b(Sol):
    title = "28 · Solution 5b · StoreAndForward.FlushAsync"
    goal = "Traced with five waiting samples, batch size 2, and a link that breaks after two sends"
    module, anchor = "28", "public async Task<int> FlushAsync"
    steps = [
        ("_store.Peek(batchSize)", "Look at the two oldest. They stay in the store.", "batch = [1, 2]\nstore = [1, 2, 3, 4, 5]"),
        ("batch.Count == 0", "Anything there?", "2: go on"),
        ("await send(batch)", "Send, and wait for the server's confirmation.", "the server has 1, 2"),
        ("_store.RemoveOldest(batch.Count)", "It returned without an exception. NOW they may go.", "store = [3, 4, 5]"),
        ("delivered += batch.Count", "", "delivered = 2"),
        ("_store.Peek(batchSize)", "Second round: sent, confirmed, removed.", "batch = [3, 4]\ndelivered = 4"),
        ("_store.Peek(batchSize)", "Third round.", "batch = [5]"),
        ("await send(batch)", "This time the link is gone. The await throws.", "IOException"),
        ("catch (IOException)", "Caught. Leave the loop. The line that removes is never reached.", "store = [5]"),
        ("return delivered", "The next timer tick starts again at sample 5.", "4"),
    ]
    why = [
        "Peek, send, remove, in that order. Whatever happens between those steps, a crash, a power cut, an exception, the sample is still in the store. The worst outcome is that it is sent twice.",
        "Sent twice is the price, and it is real: when the server stored the batch and only the confirmation was lost, the batch goes out again. This is at-least-once delivery (module 25), and the server deals with it by using tag and time as an idempotency key (module 24).",
        "Only `IOException` is caught. It means 'the link', and waiting is the right reaction. Any other exception is a defect in the sender or the data, and swallowing it would turn a bug into a buffer that silently fills for ever.",
        "`break`, not retry. The method is called on a timer, so the retry already exists, with a pause built in. A second loop in here would hammer a dead link.",
        "The removal is after the `try` block, not inside it. If `RemoveOldest` itself failed, that must not be mistaken for a broken link.",
        "Oldest first, in batches. Order is preserved for the server, and a night's backlog goes out in sensible pieces (module 27) instead of one giant request or ten thousand small ones.",
        "`ConfigureAwait(false)`: this is library code with no user interface to return to (module 22).",
    ]


class S28E6a(Sol):
    title = "28 · Solution 6a · LineHub.Join"
    goal = "Traced with screen c1 joining line-3 as its first member"
    module, anchor = "28", "public void Join"
    steps = [
        ("lock (_gate)", "Joins, disconnects and publishes come from many threads. One at a time in here.", ""),
        ("!_groups.TryGetValue(group, out members)", "Does this group exist yet?", "line-3: no"),
        ("members = new Dictionary<string, IClientConnection>()", "Then it is created now,", "members = { }"),
        ("_groups[group] = members", "and registered under its name.", "line-3 -> { }"),
        ("members[client.Id] = client", "Store the connection under its id.", "line-3 -> { c1 }"),
    ]
    why = [
        "Groups are not declared anywhere. A group exists from the moment its first member joins, which is how SignalR behaves too.",
        "`members[client.Id] = client` and not `members.Add(...)`. A screen that reconnects, or a page that calls 'watch' twice, joins again. With the indexer that is harmless; with `Add` it would throw.",
        "The inner collection is a dictionary by connection id, so that `Disconnect` can remove a connection without searching, and a connection cannot be in a group twice.",
        "Everything is under one lock. A plain `Dictionary` is not safe for use from several threads, and 'look up, create if missing, add' must happen as one step. A `ConcurrentDictionary` would protect each call but not the three together.",
        "Nothing slow happens inside the lock: two dictionary operations. That is the rule that keeps a single lock from becoming a bottleneck.",
    ]


class S28E6c(Sol):
    title = "28 · Solution 6c · LineHub.PublishAsync"
    goal = "Traced with line-3 = { A, B (closed tab), C } and the message 'tick'"
    module, anchor = "28", "public async Task<int> PublishAsync"
    steps = [
        ("List<IClientConnection> targets", "Declared outside the lock, so that it is still there afterwards.", ""),
        ("lock (_gate)", "Take the lock, briefly.", ""),
        ("!_groups.TryGetValue(group, out members)", "Is there such a group?", "line-3: yes"),
        ("targets = members.Values.ToList()", "A COPY of the members. The lock is released on the next line.", "targets = [A, B, C]"),
        ("targets.Select(client => SendOrDropAsync(client, message))", "Outside the lock: describe one send per target. LINQ is lazy, nothing runs yet.", "sends: A, B, C"),
        ("await Task.WhenAll(sends)", "This starts all three, and waits for them together.", "results =\n[true, false, true]"),
        ("results.Count(delivered => delivered)", "", "returns 2"),
    ]
    why = [
        "Copy under the lock, send outside it. The copy is a snapshot that nobody else can change, so the loop over it is safe. The network traffic, which can take seconds, happens while other threads are free to join and disconnect.",
        "C# refuses to compile an `await` inside a `lock`, for exactly this reason: a lock held across a wait blocks every other thread for as long as the slowest client takes.",
        "`Select` is lazy (module 03): the sends start when `WhenAll` walks through the sequence, one right after the other without waiting, so all of them are in flight together. The total time is that of the slowest screen, not the sum of all screens.",
        "`Task.WhenAll` on tasks that return `bool` gives a `bool[]`. Because `SendOrDropAsync` never throws, `WhenAll` cannot fail either, and one dead connection costs one `false` in that array.",
        "A member that joins after the copy was taken misses this message. That is unavoidable in any design, and it is the reason a screen loads the current state after joining instead of relying on pushes alone.",
        "For a group nobody joined the answer is 0, not an exception. Publishing must not care whether anybody is looking.",
    ]


class S28E6d(Sol):
    title = "28 · Solution 6d · LineHub.SendOrDropAsync"
    goal = "Traced with client B, whose browser tab was closed"
    module, anchor = "28", "private async Task<bool> SendOrDropAsync"
    steps = [
        ("await client.SendAsync(message)", "Try to send.", "B: throws IOException"),
        ("catch (Exception)", "Any failure to send ends up here.", ""),
        ("Disconnect(client.Id)", "This connection is dead. Take it out of every group.", "line-3 = { A, C }"),
        ("return false", "Tell the caller: not delivered. No exception leaves.", "false"),
        ("return true", "For A and C the send simply works.", "true"),
    ]
    why = [
        "This small method is a firewall. Whatever goes wrong with one connection stays with that connection, and comes out as a plain `false`.",
        "`catch (Exception)` is right here, although exercise 5 insisted on catching only `IOException`. The difference: there, an unknown error had to stay visible. Here, the policy for *every* send failure is the same, drop that connection, and the failure is still reported through the return value.",
        "`Disconnect` takes the lock itself. That is safe because this method runs outside the lock; `PublishAsync` released it before starting the sends.",
        "Removing the dead connection at once means the next publish does not try it again. Without that, every message would wait for the same timeout on the same closed tab.",
        "In real SignalR the framework does this for you and calls `OnDisconnectedAsync` (`OnDisconnected` in SignalR 2) on your hub. What stays your job is the same idea one level up: one bad consumer must not hurt the others.",
    ]


class S28E7b(Sol):
    title = "28 · Solution 7b · DeviceMonitor.StatusOf"
    goal = "Traced with stale after 30 s, offline after 120 s; press7 last seen at 06:00:00, now 06:00:45"
    module, anchor = "28", "public DeviceStatus StatusOf"
    steps = [
        ("!_lastSeen.TryGetValue(deviceId, out seen)", "Was this device ever heard from?", "seen = 06:00:00"),
        ("var silence = now - seen", "How long has it been quiet?", "silence = 45 s"),
        ("silence < _staleAfter", "", "45 s < 30 s: no"),
        ("silence < _offlineAfter", "", "45 s < 120 s: yes\nreturn Stale"),
        ("return DeviceStatus.Offline", "Reached when both comparisons fail.", "at 06:02:00 and later"),
    ]
    why = [
        "The status is computed from two facts, 'last seen' and 'now'. It is not a field that somebody has to keep up to date, so it cannot be out of date.",
        "This matters because going silent is not an event. Nothing calls your code when a cable is pulled. Only a question asked later, 'how long has it been?', can find out.",
        "`Unknown` is its own answer. A device that was never heard from is different from one that was there and left, and a screen should show the difference.",
        "The comparisons run from the shortest limit to the longest and return early, so each line only has to state its upper bound.",
        "`Stale` is the useful middle. It says 'the value is probably still right, but do not bet on it', which is what an operator needs to know before acting on a number.",
        "`now` is a parameter again. And it is the receiver's clock on both sides of the subtraction: 'last seen' is when *we* got the message, not the timestamp the device wrote into it. Device clocks are wrong more often than you would like.",
    ]


class S28E7c(Sol):
    title = "28 · Solution 7c · DeviceMonitor.TakeChanges"
    goal = "Traced with press7, announced as Online, and now silent for 45 seconds"
    module, anchor = "28", "public List<StatusChange> TakeChanges"
    steps = [
        ("new List<StatusChange>()", "", "changes = []"),
        ("foreach (var deviceId in _lastSeen.Keys)", "Every device that was ever seen, in the order of the ids.", "deviceId = press7"),
        ("StatusOf(deviceId, now)", "What is it now?", "current = Stale"),
        ("!_announced.TryGetValue(deviceId, out announced)", "What did we last tell the world?", "announced = Online"),
        ("current != announced", "Different?", "Stale != Online: yes"),
        ("changes.Add(", "That is news: from where, to where.", "[press7: Online -> Stale]"),
        ("_announced[deviceId] = current", "Remember that it has been said.", "announced = Stale"),
        ("current != announced", "The next timer tick, ten seconds later: still Stale.", "Stale != Stale: no\nnothing added"),
        ("return changes", "", "[] on that tick"),
    ]
    why = [
        "Two dictionaries with two meanings: `_lastSeen` holds what is true, `_announced` holds what has been said. A change is the difference between them. This pattern is called edge detection, and it turns a state into events.",
        "Updating `_announced` in the same step as adding the change is what makes each change appear once. Forget it, and every tick repeats the news.",
        "The method reuses `StatusOf`. There is one place that knows how silence becomes a status.",
        "A device with no entry in `_announced` counts as `Unknown`, so its first message produces 'Unknown to Online' without a special case.",
        "If the timer misses a step, for instance because the service was paused, the change still reads correctly: 'Online to Offline'. It reports where the world was told the device is, and where it is now.",
        "`_lastSeen` is a `SortedDictionary`, so the changes come out in a fixed order. That makes tests stable and logs comparable.",
        "The class has no lock. In production `Seen` is called from the message handler and `TakeChanges` from a timer, on different threads, so both go under one lock, as in exercise 6. It is left out here to keep the idea in view.",
        "The caller pushes the returned changes to the screens (exercise 6) and may write them to a table. A list of when each machine went offline and came back is often the most-read report in the plant.",
    ]
