# 28 · Real time and devices

**Level:** advanced · **Time:** 6–7 hours · **Prerequisites:** 04, 06, 22, 24 (25 and 27 help)

> **Who this is for:** the data you integrate does not start in a database. It starts in a press,
> an oven or a scale, as bytes on a wire, many times a second, on a network that goes down. And
> the people who need it are standing at the line, looking at a screen that should change by
> itself. This module covers both ends: how machines speak (**Modbus**, **OPC UA**, **MQTT**),
> how to move what they say without losing it (**report by exception**, **store and forward**),
> and how to push it to screens (**SignalR**). All of it in plain C# that runs on .NET Framework.

<!-- real-world:start -->
## Real-world example

**The situation.** The line network goes down for 20 minutes during a switch replacement. When it
comes back, 20 minutes of temperature readings are missing, on the batch the customer audits.

**What goes wrong.** The collector sends each reading as it is measured, and if the send fails, the
reading is gone. Every value is sent every second even when nothing changed, so the network is busy
for no reason. When a device dies, the screen keeps showing its last value as if it were live.

**The solved pattern.** **Buffer locally, send changes, and know who is alive.** Store-and-forward
keeps readings in a local store until the server confirms them. Report-by-exception sends a value
only when it moves past a deadband. A heartbeat marks a quiet device as stale. MQTT, OPC UA and
every historian are built on these ideas. Exercise 1 routes MQTT topics, 2 and 3 talk Modbus, 4 is
report-by-exception, 5 store-and-forward, 6 pushes to screens, and 7 watches device health.

**Interview version:** "Design a pub/sub system."
**Job version:** the network drops for 20 minutes, and not one reading is lost.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

So far in this course, a program asked and something answered: a database, a web API. On a shop
floor the direction turns around. A machine has news (a temperature, a finished part, an alarm)
whether anybody asked or not, and it has it constantly.

Follow one temperature from the press to the eyes of the shift leader. It passes four stations,
and each one has its own problem.

```mermaid
flowchart LR
    subgraph P["On the plant floor"]
        direction LR
        dev["press<br/>(sensor, PLC)"] -->|"1 · bytes<br/>Modbus, OPC UA"| edge["edge PC<br/>next to the line"]
    end
    edge -->|"2 · only what changed<br/>buffered when the link is down"| broker["broker or server<br/>MQTT, HTTP"]
    broker -->|"3 · store"| db[("time-series<br/>table")]
    broker -->|"4 · push<br/>SignalR"| screen["screens<br/>at the line"]
```

1. **Getting the value out of the machine.** A controller does not speak JSON. Old and simple
   ones speak **Modbus**: you send eight bytes that mean "give me register 100", and get bytes
   back. Newer ones speak **OPC UA**, which is far richer. Either way, a small computer near
   the line, the **edge** PC, does the asking. Asking again and again is called **polling**.
2. **Getting it off the plant floor.** Reading ten times a second produces mostly the same number.
   Sending all of it is waste, so you send a value only when it changed enough to matter:
   **report by exception**. And the link from the line to the server room *will* be down
   sometimes. What was measured in the meantime must not be lost, so every value goes into a
   local buffer first and leaves it only after the server confirmed it: **store and forward**.
   Many plants put a **broker** in the middle that speaks **MQTT**: devices *publish* to a
   named **topic**, and whoever is interested *subscribes*.
3. **Keeping it.** Measurements over time are **time-series** data: a tag, a time, a value,
   millions of rows, almost never updated. Module 27's batching is how they get into SQL Server.
4. **Showing it.** A web page that asks "anything new?" every second is polling again, with
   hundreds of screens. Instead the server keeps a connection open to each screen and **pushes**.
   In .NET the library for that is **SignalR**.

One more thing travels with every value: **is its source still alive?** A screen that shows
"81.5 °C" in calm green while the sensor has been unplugged for an hour is worse than an empty
screen. So each device is watched for silence.

### Key terms

| Term | Meaning |
|---|---|
| **PLC** | programmable logic controller: the industrial computer that runs a machine |
| **edge** | a computer close to the machines that collects their data and passes it on |
| **polling** | asking again and again whether there is something new |
| **push** | the side that has the news sends it without being asked |
| **Modbus** | a very simple, very widespread protocol for reading and writing numbered values in a device |
| **register** | one numbered 16-bit value in a Modbus device |
| **byte order (endianness)** | which byte of a multi-byte number is sent first |
| **CRC** | a checksum sent with the data, so the receiver can tell that bytes were damaged |
| **OPC UA** | a rich industrial protocol with named, typed values, subscriptions and security |
| **MQTT** | a light publish/subscribe protocol; devices publish to topics on a broker |
| **topic** | the name a message is published under, written like a path: `plant1/line3/press7/temperature` |
| **deadband** | the smallest change that counts as a change |
| **report by exception** | sending a value only when it changed by the deadband or more |
| **store and forward** | keep data locally first, send when possible, delete after confirmation |
| **heartbeat** | a regular "I am alive" message |
| **hub** | the server-side object in SignalR that clients connect to and that pushes to them |
<!-- plain-words:end -->

> **On .NET Framework:** everything in the exercises is C# 7.3 and runs unchanged. The libraries
> differ, and it matters which you pick (checked December 2026, so look again before you install):
> **SignalR** exists twice. *ASP.NET SignalR* 2.x (`Microsoft.AspNet.SignalR`) is the server for
> Framework; *ASP.NET Core SignalR* is the server for modern .NET. They are not compatible with
> each other, in either direction. The Core **client** package
> (`Microsoft.AspNetCore.SignalR.Client`) does install on Framework 4.6.2 and later, so a
> Framework WinForms or service program can talk to a modern hub. **MQTTnet** 4.x supports
> Framework; version 5 targets modern .NET only. The OPC Foundation's **OPC UA** packages
> (`OPCFoundation.NetStandard.Opc.Ua.*`) list .NET Framework 4.8 among their targets.
> `System.IO.Ports.SerialPort` is built into Framework and is a NuGet package on modern .NET.

## What you need

- Modules 04 (async), 06 (exceptions), 22 (C# 7.3) and 24 (retries and idempotency).
- Helpful: module 25 (at-least-once delivery) and module 27 (batching).
- No device, no broker, no network. The protocol exercises work on plain byte arrays, which is
  also how you should test protocol code at work. `Support/Devices.cs` has a fake buffer store,
  a fake link that can be cut, and fake screens.

## The short version, for experienced developers

- Protocol code is byte arrays in, byte arrays out. Keep it free of sockets and serial ports so
  it can be tested with literal bytes. Shift and mask; never `BitConverter` on wire data without
  thinking about byte order.
- Modbus: big-endian registers, CRC low byte first, 32-bit values in two registers whose order
  is the vendor's choice. An exception response is function code + 0x80.
- MQTT: topics are a tree, `+` is one level, `#` is the rest. QoS 1 is at-least-once, so
  consumers are idempotent (module 24). Use retained messages for "current state" and a last
  will for "this device died".
- Do not forward every sample. Deadband plus a maximum silence, compared against the last
  *reported* value.
- Edge rule: write locally first, send from the local store, delete after the acknowledgement.
  Bounded, oldest dropped first, drops counted.
- SignalR: groups per line or machine, never hold a lock across a send, drop connections that
  fail, and treat a push as a hint. The screen must be able to load current state by itself.
- A value without a freshness status is a lie waiting to happen. Track last-seen per device.

| You know (TypeScript / Node) | Here |
|---|---|
| `socket.io` rooms, `io.to("line-3").emit(...)` | SignalR groups, `Clients.Group("line-3").SendAsync(...)` |
| `Buffer.readUInt16BE(offset)` | `(ushort)((bytes[i] << 8) \| bytes[i + 1])`, or `BinaryPrimitives.ReadUInt16BigEndian` on modern .NET |
| the `mqtt` package (MQTT.js) | MQTTnet |
| `modbus-serial`, `node-opcua` | NModbus and similar; the OPC Foundation UA stack |
| `setInterval` polling a REST endpoint | exactly what SignalR and MQTT replace |

## How machines speak: Modbus, OPC UA, MQTT

| | Modbus (RTU on serial, TCP on Ethernet) | OPC UA | MQTT |
|---|---|---|---|
| Age and spread | 1979, in almost everything | 2008, standard on modern controllers | 1999, the usual choice for plant-to-IT |
| Shape | you ask, the device answers | you ask, or subscribe and are told | devices publish, a broker distributes |
| Data model | numbered 16-bit registers, no names, no types | a tree of named, typed nodes with units and timestamps | any bytes on a named topic; meaning is by agreement |
| Security | none | certificates, encryption, users | TLS and logins on the broker |
| You need to know | the vendor's register list | the server address and node ids | broker address and the topic layout |

**Modbus** has no names. The manual says "register 100 and 101: oil temperature, float,
high word first", and your code turns that sentence into a number. Exercises 2 and 3 do exactly
this. On a serial line (**RTU**), a frame is: unit address, the **PDU** (function code and data),
and a CRC. On Ethernet (**Modbus TCP**), the same PDU travels behind a 7-byte header and without
a CRC, because TCP already protects the data. That is why exercise 3 parses the PDU only: it
is the part both share.

```text
RTU request, "device 1: read 2 holding registers from address 100"
01      03          00 64        00 02        85 D4
unit    function    start (BE)   count (BE)   CRC (low byte first)
```

In real projects you take a library for the transport, for example NModbus, and still need to
understand the frame when the device does not answer and you sit in front of a serial sniffer.

**OPC UA** is the opposite: a self-describing server. You browse a tree, find
`ns=2;s=Press7.OilTemperature`, and **subscribe**. The server then sends changes by itself, with
a status code and a source timestamp for each value, and its subscription settings include a
deadband like the one you build in exercise 4. It also needs certificates on both sides, which
is where most first connections fail. There is no OPC UA exercise, because the protocol is far
too large to write by hand and a real server is needed to learn the library. The ideas you need
on the day are in this module: subscriptions instead of polling, deadbands, quality and
timestamps per value, and watching for silence.

**MQTT** moves data *between* systems. A device connects to the **broker** and publishes
`81.5` on the topic `plant1/line3/press7/temperature`. It does not know who listens.

- **Topic filters** (exercise 1): a subscriber asks for `plant1/line3/#` or
  `plant1/+/+/temperature`.
- **QoS** (quality of service) per message: 0 is "send once, may be lost", 1 is "repeat until
  acknowledged, may arrive twice", 2 is "exactly once between client and broker" and costs
  twice the messages. QoS 1 with an idempotent consumer (module 24) is the usual choice.
- **Retained message**: the broker keeps the last message of a topic and gives it to every new
  subscriber at once. A screen that connects sees the current temperature immediately instead
  of waiting for the next change.
- **Last will**: a message the device hands to the broker when it connects, to be published
  *by the broker* if the device disappears without saying goodbye. The standard use is a retained
  `status` topic: the device publishes `online`, its last will is `offline`.
- **Session**: with a persistent session, the broker queues QoS 1 messages for a subscriber that
  is briefly away.

## Pushing to screens: SignalR

A SignalR **hub** is a class on the server. Browsers and programs connect to it and stay
connected (WebSockets when possible, with fallbacks). The server can then call a named handler
on one client, on all, or on a **group**.

```csharp
// ASP.NET Core SignalR (modern .NET)
public class LineHub : Hub
{
    public Task Watch(string line)                                    // called by the screen
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, line);
    }
}

// anywhere else on the server, with IHubContext<LineHub> injected:
await _hub.Clients.Group("line-3").SendAsync("reading", "press7", 81.5);
```

```csharp
// ASP.NET SignalR 2 (.NET Framework)
public class LineHub : Hub
{
    public Task Watch(string line)
    {
        return Groups.Add(Context.ConnectionId, line);
    }
}

// anywhere else on the server:
var hub = GlobalHost.ConnectionManager.GetHubContext<LineHub>();
hub.Clients.Group("line-3").reading("press7", 81.5);                  // 'dynamic': the method name is not checked
```

| | ASP.NET SignalR 2 (Framework) | ASP.NET Core SignalR |
|---|---|---|
| Getting a hub from outside | `GlobalHost.ConnectionManager.GetHubContext<T>()` | inject `IHubContext<T>` |
| Calling a client | `Clients.Group(g).reading(...)` (dynamic) | `Clients.Group(g).SendAsync("reading", ...)`, or a typed hub `Hub<ILineClient>` |
| Client reconnects | automatic by default | opt in with `.WithAutomaticReconnect()` |
| More than one server | backplane: SQL Server, Redis or Service Bus | Redis backplane (with sticky sessions) or Azure SignalR Service |
| Talks to the other one | no | no |

Exercise 6 builds what sits underneath both: a table of groups and a fan-out that one dead
or slow screen cannot hold up.

Two rules save a lot of grief. **Group membership is lost when a connection drops**, so the
client joins its groups again after every reconnect. And **a push is a hint, not the truth**: a
screen that was disconnected for a minute missed a minute of pushes, so after connecting it
loads the current state with an ordinary request, and only then relies on pushes.

## Storing measurements

A time-series table is narrow and enormous.

```sql
CREATE TABLE dbo.Samples
(
    TagId  int          NOT NULL,
    At     datetime2(3) NOT NULL,        -- UTC, from the device or the edge, not the server's arrival time
    Value  float        NOT NULL,
    CONSTRAINT PK_Samples PRIMARY KEY CLUSTERED (TagId, At)
);
```

- The primary key `(TagId, At)` is also the **idempotency key**: a sample that arrives twice
  (exercise 5 shows why it will) hits the key and is skipped (`INSERT ... WHERE NOT EXISTS`).
- Write with batches (module 27). Read with a time range per tag, which this key serves directly.
- Keep raw data for weeks, not for ever. Roll it up into per-minute or per-hour rows
  (min, max, average, count) and delete the raw rows by date. Partitioning by month makes that
  delete cheap.
- Report by exception changes how you read: "the value at 10:15" is the last sample *at or
  before* 10:15, not a row with that time.
- Many plants already have a **historian** (a product built for this). Ask before building one.

## Run it

```bash
make examples M=28     # Windows: .\course examples 28    the tour in Examples/DeviceTour.cs
make test M=28         # Windows: .\course test 28        your exercises
make solutions M=28    # Windows: .\course solutions 28   the reference solutions
```

Read `Examples/DeviceTour.cs` first. It shows why byte order bites, holds a whole Modbus
conversation with literal bytes, gives three subscribers their own view of one topic tree, turns
3,600 readings into about a dozen reports, gets through a night without network, shows why the
server will see duplicates, and ends with one message travelling from the broker to a screen.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

The seven exercises follow one temperature along the path in the picture at the top. They do
not depend on each other.

| # | You build | Station |
|---|---|---|
| 1 | an MQTT topic filter | who gets which message |
| 2 | a Modbus request with its checksum | asking the machine |
| 3 | a Modbus response parser | understanding the answer |
| 4 | a deadband filter | sending only what matters |
| 5 | a store-and-forward buffer | surviving a dead link |
| 6 | a hub with groups | pushing to screens |
| 7 | a device monitor | knowing that the source is alive |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

As in modules 26 and 27, anything that needs the time gets it as a parameter, `DateTime now`.
Do not call `DateTime.UtcNow` inside.

### Exercise 1 · Who gets this message: `TopicFilter.Matches`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Decide whether a topic such as `plant1/line3/press7/temperature` matches a subscriber's filter
such as `plant1/+/press7/#`. File: `Exercises/TopicFilter.cs`.

A broker does this for you. You still need it in your head, and sometimes in your code: to route
incoming messages to handlers inside one program, or to check a topic layout in a test.

**New ideas you will use**

- `text.Split('/')` cuts a string into an array at every slash. `"a/b/c"` becomes three **levels**.
- Two arrays are walked with one index `i`. Before reading `topicLevels[i]`, make sure the topic is that long.
- A `return` inside a loop ends the whole method. The first level that decides the answer returns it.

**A plan in plain words**

1. Split the filter and the topic at `/`.
2. If the topic starts with `$` and the filter's first level is `+` or `#`: no match.
3. Walk the filter's levels with an index:
   - the level is `#`: the answer is "is this the filter's last level?". Return it.
   - the topic has no level at this position: no match.
   - the level is not `+` and differs from the topic's level: no match.
4. The loop ended without a decision: it is a match only if both have the same number of levels.

<details>
<summary>Hint 1</summary>

The `#` check comes first inside the loop, before you look at the topic at all. That is what
makes `plant1/#` match `plant1`: at index 1 the filter says `#`, and it does not matter that the
topic has nothing there.

</details>

<details>
<summary>Hint 2</summary>

```csharp
if (filterLevels[i] == "#") return i == filterLevels.Length - 1;
if (i >= topicLevels.Length) return false;
if (filterLevels[i] != "+" && filterLevels[i] != topicLevels[i]) return false;
```

</details>

**Common mistakes**

- `topic.StartsWith(filterWithoutWildcards)`. Then `plant1/line3` also matches `plant1/line33`.
- Forgetting the length check at the end. `plant1/+` then matches `plant1/line3/press7`.
- Comparing without regard to case. MQTT topics are case-sensitive, and `Line3` is another topic than `line3`.
- Letting `#` match in the middle. `a/#/c` is not a valid filter, and it matches nothing here.

**Check it:** `make test M=28 EX=1` &nbsp;·&nbsp; Windows: `.\course test 28 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Eight bytes on a serial line: `ModbusRtu`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Build the request "device 1, give me 2 holding registers from address 100", including the
checksum that the device uses to see whether the bytes arrived undamaged.
File: `Exercises/ModbusRtu.cs`.

**New ideas you will use**

- A `byte` is 8 bits (0 to 255), a `ushort` is 16 bits (0 to 65,535). A 16-bit number travels as two bytes.
- `value >> 8` shifts the bits 8 places to the right: what remains is the **high byte**. `value & 0xFF` keeps only the lowest 8 bits: the **low byte**.
- `^` is XOR: each bit of the result is 1 when the two input bits differ.
- C# calculates with `int`. After `>>`, `^` or `&` on a `ushort` the result is an `int`, so you cast it back: `(ushort)(...)`, `(byte)(...)`.
- Hex numbers like `0xA001` are ordinary numbers written in base 16. Protocol manuals use them because two hex digits are exactly one byte.

**A plan in plain words**

`Crc16(data, count)`:

1. Start with `crc = 0xFFFF`.
2. For each of the first `count` bytes: XOR the byte into `crc`. Then, eight times: look at the lowest bit of `crc`; shift `crc` right by one; if that lowest bit was 1, XOR `crc` with `0xA001`.
3. Return `crc`.

`BuildReadHoldingRegisters(unit, start, count)`:

1. `count` outside 1 to 125: throw `ArgumentOutOfRangeException`.
2. Make a `byte[8]`. Fill in unit, `0x03`, start high, start low, count high, count low.
3. Compute the CRC of the first 6 bytes.
4. Put its **low** byte at position 6 and its high byte at position 7.

<details>
<summary>Hint 1</summary>

One round of the inner loop:

```csharp
if ((crc & 1) != 0)
{
    crc = (ushort)((crc >> 1) ^ 0xA001);
}
else
{
    crc = (ushort)(crc >> 1);
}
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
frame[2] = (byte)(start >> 8);
frame[3] = (byte)(start & 0xFF);
```

and for the CRC the other way round: `frame[6] = (byte)(crc & 0xFF); frame[7] = (byte)(crc >> 8);`

</details>

**Common mistakes**

- The CRC high byte first. Everything else in Modbus is high byte first, the CRC is the one exception, and a device simply does not answer a frame with a wrong CRC.
- Computing the CRC over all 8 bytes, including the two empty ones where it will go.
- Shifting before testing the lowest bit. Test first, then shift.
- `BitConverter.GetBytes(start)` for the address. On a PC that gives the low byte first, which is the wrong order here.

**Check it:** `make test M=28 EX=2` &nbsp;·&nbsp; Windows: `.\course test 28 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · What the device answered: `ModbusResponse`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Turn the bytes of an answer into register values, turn two registers into a temperature, and
refuse everything that is not a proper answer. File: `Exercises/ModbusResponse.cs`.

**New ideas you will use**

- `(high << 8) | low` is the reverse of exercise 2: shift the high byte up and put the low byte beside it with OR.
- A device can answer "no". It then sends the function code with its top bit set (`0x03` becomes `0x83`) and a one-byte reason.
- Two kinds of failure, two exception types: `ModbusException` (the device understood and refused; the code says why) and `ModbusFrameException` (the bytes make no sense; probably a damaged or wrong frame).
- A `float` is 32 bits. `BitConverter.ToSingle(BitConverter.GetBytes(bits), 0)` takes a 32-bit integer and reads the same bits as a float. Because both calls run on the same computer, its byte order cancels out.

**A plan in plain words**

`ParseRegisters(pdu, expectedCount)`:

1. `null` or shorter than 2 bytes: `ModbusFrameException`.
2. First byte `0x83`: `ModbusException` with the second byte as code.
3. First byte anything but `0x03`: `ModbusFrameException`.
4. Second byte must be `2 × expectedCount`, and the whole length must be `2 +` that. Otherwise `ModbusFrameException`.
5. Read the registers: for register `i`, the high byte is at `2 + 2*i` and the low byte right after it.

`ToSingle(first, second, order)`:

1. Decide which of the two is the high word, from `order`.
2. `bits = (high << 16) | low`, as a `uint`.
3. Reinterpret the bits as a float.

<details>
<summary>Hint 1</summary>

```csharp
registers[i] = (ushort)((pdu[2 + 2 * i] << 8) | pdu[3 + 2 * i]);
```

</details>

<details>
<summary>Hint 2</summary>

Cast before shifting, or the shift happens in a signed `int` and values with the top bit set
(every negative float) go wrong:

```csharp
var bits = ((uint)high << 16) | low;
```

</details>

**Common mistakes**

- Trusting the length byte and reading. A cut-off frame then throws `IndexOutOfRangeException` from deep inside, which tells the caller nothing.
- Treating the exception answer as a frame error. "Illegal data address" (code 2) means your register list is wrong; a retry will never help. A damaged frame may well be worth a retry (module 24).
- Guessing the word order. Both orders give *a* number, with no error. Test with a known value from the machine's display.
- `(float)bits`. That converts the integer 1,103,626,240 into the float 1.1 billion. You want the same bits read differently, not a conversion.

**Check it:** `make test M=28 EX=3` &nbsp;·&nbsp; Windows: `.\course test 28 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Only say it when it changed: `ReportByException.ShouldReport`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

A temperature is read ten times a second and stays at 80 degrees for hours. Decide for each
reading whether it is worth sending. File: `Exercises/ReportByException.cs`.

**New ideas you will use**

- `Math.Abs(a - b)` is the distance between two numbers, whichever is larger.
- The class remembers three things between calls: whether it has reported at all, the last reported value, and when that was. One instance watches one signal.
- Subtracting two `DateTime` values gives a `TimeSpan`, which can be compared with another `TimeSpan`.

**A plan in plain words**

1. Report when nothing was reported yet,
2. or when the value is the deadband or more away from the last **reported** value,
3. or when the last report is `_maxSilence` or longer ago.
4. If you report: remember this value and `now`. If not: change nothing.
5. Return the decision.

<details>
<summary>Hint 1</summary>

One boolean from three conditions joined with `||`. `||` stops at the first true one, so the
fields are not looked at before the first report.

</details>

<details>
<summary>Hint 2</summary>

```csharp
var report = !_hasReported
    || Math.Abs(value - _lastReported) >= _deadband
    || now - _lastReportedAt >= _maxSilence;
```

</details>

**Common mistakes**

- Comparing with the previous **reading** instead of the last **report**. A value that creeps up by 0.2 a second is then never reported, however far it goes.
- Updating the remembered value on every call. Same bug, different place.
- No maximum silence. A value that really is constant then looks exactly like a dead sensor.
- One instance for several signals.

**Check it:** `make test M=28 EX=4` &nbsp;·&nbsp; Windows: `.\course test 28 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Measure now, deliver later: `StoreAndForward`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

The link between the line and the server is down for the night. In the morning every sample
must be there, in order. File: `Exercises/StoreAndForward.cs`.

This is the outbox of module 25 again, on a small computer with a disk that can fill up.

**New ideas you will use**

- Two separate jobs: `Record` only writes to the local store. `FlushAsync` only sends from the local store. Measuring never waits for the network.
- **Peek, send, then remove.** `_store.Peek(n)` looks at the oldest samples without removing them. They are removed after `await send(batch)` has returned, which is the server's confirmation.
- `catch (IOException)` catches the one failure that means "link down". Anything else is a bug and must stay visible.
- A buffer needs a limit. When it is full, something has to give: here the oldest sample, and the loss is counted.

**A plan in plain words**

`Record(sample)`:

1. If the store already holds `_capacity` samples: remove the oldest one, add 1 to `Dropped`.
2. Append the sample.

`FlushAsync(send, batchSize)`:

1. Loop: peek at up to `batchSize` samples. None: stop.
2. `await send(batch)` inside a `try`.
3. `catch (IOException)`: stop the loop. Remove nothing.
4. After the `try`: remove `batch.Count` samples from the store and add them to the delivered count.
5. Return the count.

<details>
<summary>Hint 1</summary>

The removal is *after* the `try`/`catch` block, not inside the `try`. It is only reached when the
send did not throw, because the `catch` leaves the loop with `break`.

</details>

<details>
<summary>Hint 2</summary>

```csharp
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
```

</details>

**Common mistakes**

- Removing first and sending after. A power cut between the two loses the batch for good.
- `catch (Exception)`. A bug in the sender then looks like a dead link for ever, and the buffer quietly fills.
- Retrying inside the loop when the send fails. The timer will call `FlushAsync` again; trying a dead link in a tight loop helps nobody (module 24).
- Sending directly from `Record` "when the link is up" and buffering only otherwise. That is two code paths, and samples overtake each other when the link comes back.

**Check it:** `make test M=28 EX=5` &nbsp;·&nbsp; Windows: `.\course test 28 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Tell the screens: `LineHub`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Build the inside of a SignalR hub: connections join groups, a message for a group goes to all
its members at once, and a closed browser tab does not disturb the others.
File: `Exercises/LineHub.cs`.

**New ideas you will use**

- A dictionary of dictionaries: group name to (connection id to connection).
- `dictionary[key] = value` adds or replaces. `dictionary.Add(key, value)` throws when the key exists.
- **Copy under the lock, send outside it.** Inside `lock` you only take a snapshot (`members.Values.ToList()`). The slow part, the network, happens after the lock is released. C# does not even allow `await` inside `lock`, and this is the reason.
- `Task.WhenAll(tasks)` waits for all sends together and gives back an array of their results. The sends run at the same time, so the slowest screen decides the duration, not the sum of all.
- A helper that **cannot throw** (`SendOrDropAsync`): it turns a failure into `false` and cleans up. That keeps one bad connection from failing the `WhenAll` for everybody.

**A plan in plain words**

1. `Join`: under the lock, find the group's dictionary or create it, then store the client under its id.
2. `Disconnect`: under the lock, remove the id from every group's dictionary.
3. `PublishAsync`: under the lock, find the group (none: return 0) and copy its members to a list. After the lock: start `SendOrDropAsync` for each, `await Task.WhenAll(...)`, count the `true` results.
4. `SendOrDropAsync`: `try` to await the client's `SendAsync` and return `true`. `catch`: call `Disconnect(client.Id)` and return `false`.

<details>
<summary>Hint 1</summary>

C# 7.3 needs the variable declared before a `lock` to be usable after it:

```csharp
List<IClientConnection> targets;
lock (_gate)
{
    ...
    targets = members.Values.ToList();
}
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
var sends = targets.Select(client => SendOrDropAsync(client, message));
var results = await Task.WhenAll(sends);
return results.Count(delivered => delivered);
```

`WhenAll` walks through `sends`, which starts every send, and then waits for all of them.

</details>

**Common mistakes**

- `foreach (var client in members.Values) await client.SendAsync(...)`. One after the other: a slow screen delays every screen after it, and a dead one ends the loop with an exception.
- Looping over the live dictionary outside the lock. A `Join` on another thread changes it during the loop, and the loop throws "collection was modified".
- Leaving dead connections in the group. Every later publish tries them again and waits for the same error.
- `Disconnect` that only removes from one group. A connection is usually in several.

**Check it:** `make test M=28 EX=6` &nbsp;·&nbsp; Windows: `.\course test 28 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Is it still alive: `DeviceMonitor`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

Keep track of when each device was last heard from, turn that into a status, and report each
change of status once, so that it can be pushed to the screens. File: `Exercises/DeviceMonitor.cs`.

**New ideas you will use**

- Status is **calculated**, not stored: it follows from "last seen" and "now". Nothing has to happen at the moment a device goes quiet, which is good, because nothing does happen then.
- **Edge detection**: comparing the current status with the one you last told the world about. You announce the change, not the state, so a device that stays offline produces one message and not one per timer tick.
- Two dictionaries: `_lastSeen` (facts) and `_announced` (what was already reported).
- `dictionary.TryGetValue(key, out value)` looks something up without throwing when it is missing.

**A plan in plain words**

1. `Seen`: store `now` under the device id.
2. `StatusOf`: not in `_lastSeen`: `Unknown`. Otherwise compute the silence `now - seen` and compare: below `_staleAfter` is `Online`, below `_offlineAfter` is `Stale`, else `Offline`.
3. `TakeChanges`: for each device id in `_lastSeen`: get its status now; get the announced status (or `Unknown`); if they differ, add a `StatusChange` to the result and store the new status in `_announced`.

<details>
<summary>Hint 1</summary>

`TakeChanges` calls your own `StatusOf`. Do not repeat the comparison of times in it.

</details>

<details>
<summary>Hint 2</summary>

```csharp
DeviceStatus announced;
if (!_announced.TryGetValue(deviceId, out announced)) announced = DeviceStatus.Unknown;

if (current != announced)
{
    changes.Add(new StatusChange(deviceId, announced, current));
    _announced[deviceId] = current;
}
```

</details>

**Common mistakes**

- Storing the status in `Seen` and never looking again. A device that goes silent then stays "Online" for ever, because silence does not call `Seen`.
- Returning every device's status from `TakeChanges` on every tick. The screens get a flood, and nobody can see what changed.
- Forgetting to remember what was announced. The same change is then reported on every tick.
- Using the server's clock for "last seen" in one place and the device's timestamp in another. Pick one clock for liveness: the receiver's.

**Check it:** `make test M=28 EX=7` &nbsp;·&nbsp; Windows: `.\course test 28 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

## Things a senior would point out

- **Keep protocol code pure.** Bytes in, values out, no sockets. Then it is tested with the
  literal frames from the vendor's manual, and the day a device misbehaves you paste the captured
  bytes into a test.
- **Every device read needs a timeout** (module 24). A serial port with the default settings
  waits for ever for a device that was switched off, and takes your polling loop with it.
- **One request at a time per serial line.** RS-485 is a shared wire. Two threads that write at
  once corrupt both frames. Put one queue in front of each port.
- **Polling has a budget.** Thirty devices at 50 ms each is a second and a half per round. Read
  neighbouring registers in one request (it is batching, module 27), and poll slow-changing
  values less often.
- **Timestamp at the source, in UTC.** A sample that sat in a buffer for eight hours was not
  measured when it arrived. Keep the device's or the edge's time with it, and keep the edge
  clock synchronized, or the night's data lands in the wrong hour.
- **Store and forward gives at-least-once, so the server is idempotent.** The example
  `At_least_once_delivery_means_the_server_must_expect_duplicates` shows the lost confirmation.
  `(tag, time)` as the key makes the repeat harmless.
- **Decide what a full buffer drops, in writing.** Oldest first keeps the present visible.
  Newest first keeps the history complete. For counters, neither loses anything if the device
  sends absolute totals (module 24's tally). Whatever you choose, count the drops and show them.
- **The buffer must survive a restart.** The exercise uses a list so that it runs anywhere. On a
  real edge PC it is SQLite, a local SQL Server Express table or an append-only file, and "sent"
  is a marker written after the acknowledgement.
- **After an outage, do not flood.** A night of backlog sent at full speed can overload the
  server that just came back. Send in batches, with a pause, and let live values go first if the
  screens need them.
- **Design the topic tree before the first device publishes.** Something like
  `site/area/line/machine/signal`, lower case, no spaces. Changing it later means changing every
  device and every subscriber. Look at Sparkplug B if you want an existing convention.
- **A push tells a screen that something changed. A request tells it what is true.** After every
  reconnect: join the groups again, load the current state, then listen.
- **Throttle what goes to people.** A value that changes 50 times a second should reach a screen
  a few times a second at most. Send the latest value on a timer, not every change.
- **Show age and quality with every value.** Grey out what is stale. OPC UA delivers a status
  code with each value; do not throw it away on the way to the screen.
- **OT networks are not IT networks.** Devices are often unpatched and unauthenticated, and
  writing a wrong value to a controller can damage a machine or hurt somebody. Read-only by
  default, writes only through a reviewed path, and talk to the automation engineers before
  anything of yours touches their network.

**Where next:** module 29 puts all of this into something that runs for months without
anybody logged in: Windows services, configuration and secrets on your own servers, and tracing
a request across several programs.
