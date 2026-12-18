using System;
using System.Collections.Generic;
using System.Linq;
using M31.TimeAndUnits.Support;

namespace M31.TimeAndUnits.Exercises
{
    /// <summary>
    /// Which shift was it? The plant thinks in local time ("the night shift starts at 22:00"); the
    /// data is stored in UTC. Twice a year the two disagree about how long a night is.
    /// </summary>
    public sealed class ShiftCalendar
    {
        private readonly TimeZoneInfo _zone;
        private readonly List<ShiftPattern> _pattern;

        public ShiftCalendar(TimeZoneInfo zone, IEnumerable<ShiftPattern> pattern)
        {
            _zone = zone;
            _pattern = pattern.OrderBy(p => p.LocalStart).ToList();
            if (_pattern.Count == 0) throw new ArgumentException("A shift pattern needs at least one shift.", "pattern");
        }

        // EXERCISE 1a: The UTC instant of a local date and time of day in the plant's zone.
        //   - local = DateTime.SpecifyKind(localDate.Date + localTime, DateTimeKind.Unspecified).
        //     ("Unspecified" means: a wall-clock reading with no zone attached yet.)
        //   - _zone.IsInvalidTime(local): that time does not exist (the clocks jumped from 02:00 to
        //     03:00). Use the first time that does: add one hour.
        //   - Convert with TimeZoneInfo.ConvertTimeToUtc(local, _zone) and return it as a
        //     DateTimeOffset with offset zero. (An ambiguous time, 01:30 on the night the clocks
        //     go back, is taken as standard time: the second 01:30.)
        public DateTimeOffset ToUtc(DateTime localDate, TimeSpan localTime)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 1b: The shift that was running at 'instant'.
        //   - Find the plant's local date at that instant (TimeZoneInfo.ConvertTime(instant, _zone)).
        //   - List every shift start of the day before, that day and the day after, in UTC (ToUtc),
        //     each with its shift's name and its local date. Sort them by UTC start.
        //   - The shift is the LAST start at or before the instant. It ends at the NEXT start.
        //   - Return new Shift(name, local date of its start, start, end).
        //   Do not add 8 hours to the start: on the night the clocks change, a night shift lasts 7 or 9.
        public Shift ShiftAt(DateTimeOffset instant)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
