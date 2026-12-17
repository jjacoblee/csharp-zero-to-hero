using System;
using System.Collections.Generic;
using M33.RunningPlant.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace M33.RunningPlant.Exercises
{
    /// <summary>
    /// Plants upgrade at different times, so messages of every version arrive for years. Instead of
    /// a reader for each version, there is ONE reader for the newest version and a chain of small
    /// steps that each lift a message one version up: v1 to v2, v2 to v3. Adding v4 later means one
    /// more step, and every old message still works.
    /// </summary>
    public sealed class MessageUpgrader
    {
        public const int Current = 3;

        private static readonly HashSet<string> V1Fields = new HashSet<string> { "line", "count", "rejects" };

        private static readonly Dictionary<int, Func<JObject, JObject>> Steps = new Dictionary<int, Func<JObject, JObject>>
        {
            { 1, V1ToV2 },
            { 2, V2ToV3 },
        };

        // EXERCISE 2a: Version 1 (2019): {"line":"L1","count":124,"rejects":4}. "count" was ALL parts, good and bad.
        //   Version 2: {"version":2,"lineId":"L1","good":120,"scrap":4}.
        //   - good = count - rejects; scrap = rejects; a missing "rejects" means 0.
        //   - Every other property is copied unchanged (a v1 sender may have added its own).
        //   - Return a new object; do not change the one you were given.
        public static JObject V1ToV2(JObject v1)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2b: Version 3 added the shift. A copy with "version" 3, and "shift": "unknown" if it has none.
        public static JObject V2ToV3(JObject v2)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2c: Any version in, the current version out.
        //   - No "version" property: it is version 1 (v1 did not have one).
        //   - Newer than Current: throw NewerVersionException(version, Current). Never guess.
        //   - While older than Current: apply the step for its version.
        //   - Return the result as compact JSON (Formatting.None).
        public string Upgrade(string json)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
