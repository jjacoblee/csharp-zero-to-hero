using System;
using System.Collections.Generic;
using M33.RunningPlant.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace M33.RunningPlant.Solutions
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
            var token = message[name];
            if (token == null || token.Type == JTokenType.Null)
            {
                errors.Add(name + " is missing");
                return 0;
            }

            long value;
            if (token.Type == JTokenType.Integer)
            {
                value = token.Value<long>();
            }
            else if (token.Type == JTokenType.Float && token.Value<double>() % 1 == 0)
            {
                value = (long)token.Value<double>();
            }
            else
            {
                errors.Add(name + " must be a whole number");
                return 0;
            }

            if (value < 0)
            {
                errors.Add(name + " cannot be negative");
                return 0;
            }

            return value;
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
            var errors = new List<string>();
            JObject message;
            try
            {
                message = JObject.Parse(json);
            }
            catch (JsonReaderException)
            {
                errors.Add("not a JSON object");
                return new ReadResult(null, errors);
            }

            var version = message["version"];
            if (version == null || version.Type != JTokenType.Integer || version.Value<int>() != Version)
            {
                errors.Add("version must be " + Version + " (upgrade it first)");
            }

            var lineId = message["lineId"];
            if (lineId == null || lineId.Type != JTokenType.String || lineId.Value<string>().Length == 0)
            {
                errors.Add("lineId is missing");
            }

            var good = ReadCount(message, "good", errors);
            var scrap = ReadCount(message, "scrap", errors);
            var shift = message["shift"] != null && message["shift"].Type == JTokenType.String ? message["shift"].Value<string>() : "unknown";

            var unknown = new Dictionary<string, JToken>();
            foreach (var property in message.Properties())
            {
                if (!Known.Contains(property.Name)) unknown[property.Name] = property.Value;
            }

            if (errors.Count > 0) return new ReadResult(null, errors);
            return new ReadResult(new ProductionReport(lineId.Value<string>(), good, scrap, shift, unknown), errors);
        }
    }
}
