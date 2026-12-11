using System;

namespace M29.Operations.Solutions
{
    /// <summary>
    /// One request passes through five programs. To find its log lines in all of them, every
    /// program must use the same id for it, and pass it on. The agreed format for passing it
    /// on is the W3C "traceparent" header:
    ///     00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
    ///     version - trace id (32 hex digits) - span id (16 hex digits) - flags
    /// The trace id names the whole journey. A span id names one step of it.
    /// </summary>
    public sealed class TraceContext
    {
        public TraceContext(string traceId, string spanId, string parentSpanId, bool sampled)
        {
            TraceId = traceId;
            SpanId = spanId;
            ParentSpanId = parentSpanId;
            Sampled = sampled;
        }

        /// <summary>The same in every program the request touches.</summary>
        public string TraceId { get; }

        /// <summary>This step.</summary>
        public string SpanId { get; }

        /// <summary>The step that caused this one, or null at the start of a trace.</summary>
        public string ParentSpanId { get; }

        /// <summary>Whether this trace is being recorded in detail.</summary>
        public bool Sampled { get; }

        /// <summary>Given: exactly 'length' characters, all of them 0-9 or a-f (lower case).</summary>
        public static bool IsLowerHex(string text, int length)
        {
            if (text == null || text.Length != length) return false;

            foreach (var c in text)
            {
                var isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
                if (!isHex) return false;
            }

            return true;
        }

        /// <summary>Given: true when the text consists of zeros only.</summary>
        public static bool IsAllZero(string text)
        {
            return text.Trim('0').Length == 0;
        }

        // EXERCISE 5a: Read an incoming traceparent header. Return false (and context = null) unless ALL of this holds:
        //   - the header is not null, and Split('-') gives exactly 4 parts
        //   - part 0 is "00"
        //   - part 1 is 32 lower-case hex digits and not all zero        (IsLowerHex, IsAllZero)
        //   - part 2 is 16 lower-case hex digits and not all zero
        //   - part 3 is 2 lower-case hex digits
        // Then: sampled = the lowest bit of the flags is set  (Convert.ToInt32(part3, 16) & 1) == 1.
        // The context has the header's span id as its SpanId, and no parent (null).
        public static bool TryParse(string header, out TraceContext context)
        {
            context = null;
            if (header == null) return false;

            var parts = header.Split('-');
            if (parts.Length != 4) return false;
            if (parts[0] != "00") return false;
            if (!IsLowerHex(parts[1], 32) || IsAllZero(parts[1])) return false;
            if (!IsLowerHex(parts[2], 16) || IsAllZero(parts[2])) return false;
            if (!IsLowerHex(parts[3], 2)) return false;

            var sampled = (Convert.ToInt32(parts[3], 16) & 1) == 1;
            context = new TraceContext(parts[1], parts[2], null, sampled);
            return true;
        }

        // EXERCISE 5b: A new step in the SAME journey: same TraceId, the given new span id,
        // this context's SpanId as the parent, same Sampled.
        public TraceContext CreateChild(string newSpanId)
        {
            return new TraceContext(TraceId, newSpanId, SpanId, Sampled);
        }

        // EXERCISE 5c: The header to send with an outgoing call:
        // "00-" + TraceId + "-" + SpanId + "-" + ("01" when sampled, otherwise "00").
        public string ToHeader()
        {
            return "00-" + TraceId + "-" + SpanId + "-" + (Sampled ? "01" : "00");
        }
    }
}
