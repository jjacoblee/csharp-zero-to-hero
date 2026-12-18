using System;
using System.Collections.Generic;
using M33.RunningPlant.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace M33.RunningPlant.Exercises
{
    /// <summary>
    /// Reads a version 3 production message. Strict about what it needs, relaxed about everything
    /// else: unknown fields are kept (a newer sender may have added them), an optional field may be
    /// missing, and a count written as 410.0 is still 410. Every problem is reported, not only the
    /// first, so one look at the error tells the sender everything to fix.
    /// </summary>
    public sealed class TolerantReader
    {
        public const int Version = 3;

        private static readonly HashSet<string> Known = new HashSet<string> { "version", "lineId", "good", "scrap", "shift" };

        // EXERCISE 1a: Read one count. Add a message to 'errors' and return 0 when it is unusable:
        //   - missing (null or JSON null): "<name> is missing"
        //   - an integer: its value. A float with no fraction (410.0): that whole number.
        //   - anything else (a string, 410.5, true): "<name> must be a whole number"
        //   - below zero: "<name> cannot be negative"
        public static long ReadCount(JObject message, string name, List<string> errors)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 1b: Read a whole message.
        //   - Not a JSON object (JObject.Parse throws JsonReaderException): one error, "not a JSON object".
        //   - "version" must be the integer 3; otherwise "version must be 3 (upgrade it first)".
        //   - "lineId": a non-empty string, else "lineId is missing".
        //   - "good" and "scrap" with ReadCount.
        //   - "shift": optional; a missing one is "unknown".
        //   - Every property not in Known goes into the unknown dictionary, unchanged.
        //   - Any errors: new ReadResult(null, errors). Otherwise the report and an empty list.
        public ReadResult Read(string json)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
