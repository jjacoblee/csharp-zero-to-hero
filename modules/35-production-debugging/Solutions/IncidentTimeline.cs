using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Solutions
{
    /// <summary>
    /// The timeline of an incident, from the logs of several servers whose clocks disagree. The first
    /// thing a post-incident review needs, and the thing people get wrong when clocks are a few
    /// seconds apart (module 31).
    /// </summary>
    public static class IncidentTimeline
    {
        // EXERCISE 6a: Merge the logs into one timeline.
        //   - clockAhead[server] is how far that server's clock is AHEAD of the reference clock
        //     (negative: behind). Correct each line: ServerTime - clockAhead. Unknown server: no correction.
        //   - correlationId not null: only lines with that id (ordinal comparison).
        //   - Sorted by corrected time; lines with the same time keep their input order.
        public static IReadOnlyList<TimelineEntry> Build(IEnumerable<LogLine> lines, IDictionary<string, TimeSpan> clockAhead, string correlationId)
        {
            return lines
                .Where(l => correlationId == null || l.CorrelationId == correlationId)
                .Select(l => new TimelineEntry(Corrected(l, clockAhead), l.Server, l.Text))
                .OrderBy(e => e.At)
                .ToList();
        }

        // EXERCISE 6b: Render it the way a review document shows it, relative to the first entry:
        //   "T+00:00:00.000 [MES-01] order 4711 received"
        //   "T+00:00:12.350 [LINE-PC-3] ..."
        //   (hours, minutes, seconds, milliseconds; an empty timeline gives no lines)
        public static IReadOnlyList<string> Render(IReadOnlyList<TimelineEntry> timeline)
        {
            if (timeline.Count == 0) return new List<string>();

            const string Elapsed = @"hh\:mm\:ss\.fff";
            var start = timeline[0].At;
            return timeline
                .Select(e => "T+" + (e.At - start).ToString(Elapsed) + " [" + e.Server + "] " + e.Text)
                .ToList();
        }

        /// <summary>The line's time on the reference clock: its server's time minus how far that clock is ahead.</summary>
        private static DateTime Corrected(LogLine line, IDictionary<string, TimeSpan> clockAhead)
        {
            TimeSpan ahead;
            return clockAhead.TryGetValue(line.Server, out ahead) ? line.ServerTime - ahead : line.ServerTime;
        }
    }
}
