using System;
using System.Collections.Generic;
using M33.RunningPlant.Support;

namespace M33.RunningPlant.Solutions
{
    /// <summary>
    /// Every message format ever sent, kept as files, run through today's code on every build.
    /// A change that breaks plant B's 2019 collector fails the build on your machine, not the
    /// shift report in plant B.
    /// </summary>
    public static class CompatibilitySuite
    {
        /// <summary>Today's code path for an incoming message: upgrade, then read. Written for you.</summary>
        public static ProductionReport Pipeline(string json)
        {
            var current = new MessageUpgrader().Upgrade(json);
            var result = new TolerantReader().Read(current);
            if (!result.Ok) throw new InvalidOperationException(string.Join("; ", result.Errors));
            return result.Report;
        }

        // EXERCISE 6: Run every saved payload through the pipeline and list what is wrong; empty means compatible.
        //   For each payload:
        //   - the pipeline throws: "<name>: threw <ExceptionType>: <message>"
        //   - LineId, Good or Scrap differ from what the payload is known to mean, one line each:
        //       "<name>: good expected 120, got 124"   (likewise "lineId" and "scrap")
        //   Keep going after a failure: the whole list is the useful answer.
        public static IReadOnlyList<string> Run(IEnumerable<SavedPayload> payloads, Func<string, ProductionReport> pipeline)
        {
            var failures = new List<string>();
            foreach (var payload in payloads)
            {
                ProductionReport report;
                try
                {
                    report = pipeline(payload.Json);
                }
                catch (Exception error)
                {
                    failures.Add(payload.Name + ": threw " + error.GetType().Name + ": " + error.Message);
                    continue;
                }

                Compare(failures, payload.Name, "lineId", payload.LineId, report.LineId);
                Compare(failures, payload.Name, "good", payload.Good, report.Good);
                Compare(failures, payload.Name, "scrap", payload.Scrap, report.Scrap);
            }

            return failures;
        }

        // Adds "<name>: <field> expected <expected>, got <actual>" when the two differ.
        private static void Compare(List<string> failures, string name, string field, object expected, object actual)
        {
            if (!Equals(expected, actual)) failures.Add(name + ": " + field + " expected " + expected + ", got " + actual);
        }
    }
}
