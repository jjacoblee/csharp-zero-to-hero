using System;

namespace M31.TimeAndUnits.Support
{
    /// <summary>The time of day on the wall: UTC, as the server's clock says. It can jump.</summary>
    public interface IWallClock
    {
        DateTimeOffset UtcNow { get; }
    }

    /// <summary>A clock that only goes forward and is never adjusted: a Stopwatch. Only differences mean anything.</summary>
    public interface IMonotonicClock
    {
        TimeSpan Elapsed { get; }
    }

    public sealed class SystemClocks : IWallClock, IMonotonicClock
    {
        private readonly System.Diagnostics.Stopwatch _watch = System.Diagnostics.Stopwatch.StartNew();

        public DateTimeOffset UtcNow
        {
            get { return DateTimeOffset.UtcNow; }
        }

        public TimeSpan Elapsed
        {
            get { return _watch.Elapsed; }
        }
    }

    /// <summary>
    /// Both clocks for tests. <see cref="Pass"/> moves both, as real time passing does.
    /// <see cref="SetWall"/> moves only the wall clock, as a time synchronization (NTP, a domain
    /// controller) or a technician changing the time does.
    /// </summary>
    public sealed class FakeClocks : IWallClock, IMonotonicClock
    {
        public FakeClocks(DateTimeOffset start)
        {
            UtcNow = start;
        }

        public DateTimeOffset UtcNow { get; private set; }

        public TimeSpan Elapsed { get; private set; }

        public void Pass(TimeSpan time)
        {
            UtcNow += time;
            Elapsed += time;
        }

        public void SetWall(DateTimeOffset utc)
        {
            UtcNow = utc;
        }
    }

    /// <summary>The plant's time zone. Windows and Linux name zones differently; this finds it on both.</summary>
    public static class PlantZones
    {
        /// <summary>US Central time (Chicago): daylight saving from the second Sunday in March to the first Sunday in November.</summary>
        public static TimeZoneInfo Central()
        {
            return Find("Central Standard Time", "America/Chicago");
        }

        /// <summary>Central European time (Berlin): daylight saving from the last Sunday in March to the last Sunday in October.</summary>
        public static TimeZoneInfo Europe()
        {
            return Find("W. Europe Standard Time", "Europe/Berlin");
        }

        private static TimeZoneInfo Find(string windowsId, string ianaId)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById(ianaId);
            }
        }
    }

    /// <summary>One shift of the plant's pattern: a name and the local time of day it starts.</summary>
    public sealed class ShiftPattern
    {
        public ShiftPattern(string name, TimeSpan localStart)
        {
            Name = name;
            LocalStart = localStart;
        }

        public string Name { get; }

        public TimeSpan LocalStart { get; }

        public override string ToString()
        {
            return Name + " from " + LocalStart.ToString(@"hh\:mm");
        }
    }

    /// <summary>A concrete shift: which one, and when it started and ended, in UTC.</summary>
    public sealed class Shift
    {
        public Shift(string name, DateTime productionDay, DateTimeOffset startUtc, DateTimeOffset endUtc)
        {
            Name = name;
            ProductionDay = productionDay;
            StartUtc = startUtc;
            EndUtc = endUtc;
        }

        public string Name { get; }

        /// <summary>The plant's local date on which the shift started.</summary>
        public DateTime ProductionDay { get; }

        public DateTimeOffset StartUtc { get; }

        public DateTimeOffset EndUtc { get; }

        /// <summary>Usually 8 hours. On the two nights a year when the clocks change, 7 or 9.</summary>
        public TimeSpan Length
        {
            get { return EndUtc - StartUtc; }
        }

        public override string ToString()
        {
            return Name + " " + ProductionDay.ToString("yyyy-MM-dd") + " (" + Length.TotalHours + " h)";
        }
    }

    /// <summary>A stretch of downtime, as recorded.</summary>
    public sealed class DowntimeEvent
    {
        public DowntimeEvent(string reason, DateTimeOffset startedUtc, TimeSpan duration, bool clockAdjusted)
        {
            Reason = reason;
            StartedUtc = startedUtc;
            Duration = duration;
            ClockAdjusted = clockAdjusted;
        }

        public string Reason { get; }

        public DateTimeOffset StartedUtc { get; }

        /// <summary>How long it really lasted, measured on the monotonic clock.</summary>
        public TimeSpan Duration { get; }

        public DateTimeOffset EndedUtc
        {
            get { return StartedUtc + Duration; }
        }

        /// <summary>True when the wall clock moved by a different amount than real time did, while the event lasted.</summary>
        public bool ClockAdjusted { get; }
    }

    /// <summary>How far a measured value can be trusted. OPC UA, OPC DA and most historians carry the same three levels.</summary>
    public enum Quality
    {
        Good = 0,
        Uncertain = 1,
        Bad = 2,
    }

    /// <summary>A value in engineering units, with its quality. A Bad value carries double.NaN.</summary>
    public struct Measurement
    {
        public Measurement(double value, Quality quality)
        {
            Value = value;
            Quality = quality;
        }

        public double Value { get; }

        public Quality Quality { get; }

        public override string ToString()
        {
            return Value + " (" + Quality + ")";
        }
    }

    /// <summary>What one counter reading meant.</summary>
    public enum CounterChange
    {
        First = 0,
        Counted = 1,
        RolledOver = 2,
        Reset = 3,
    }

    public struct CounterStep
    {
        public CounterStep(long delta, CounterChange change)
        {
            Delta = delta;
            Change = change;
        }

        /// <summary>Parts made since the last reading.</summary>
        public long Delta { get; }

        public CounterChange Change { get; }

        public override string ToString()
        {
            return "+" + Delta + " (" + Change + ")";
        }
    }

    /// <summary>What a unit measures. Two quantities can only be added or compared within one dimension.</summary>
    public enum Dimension
    {
        Mass = 0,
        Length = 1,
        Temperature = 2,
    }

    /// <summary>
    /// A unit and how to get from it to the base unit of its dimension (kg, m, kelvin):
    /// base = value * Factor + Offset. Only temperatures have an offset.
    /// </summary>
    public sealed class Unit
    {
        public static readonly Unit Kilogram = new Unit("kg", Dimension.Mass, 1);
        public static readonly Unit Gram = new Unit("g", Dimension.Mass, 0.001);
        public static readonly Unit Pound = new Unit("lb", Dimension.Mass, 0.45359237);
        public static readonly Unit Metre = new Unit("m", Dimension.Length, 1);
        public static readonly Unit Millimetre = new Unit("mm", Dimension.Length, 0.001);
        public static readonly Unit Inch = new Unit("in", Dimension.Length, 0.0254);
        public static readonly Unit Kelvin = new Unit("K", Dimension.Temperature, 1);
        public static readonly Unit Celsius = new Unit("°C", Dimension.Temperature, 1, 273.15);
        public static readonly Unit Fahrenheit = new Unit("°F", Dimension.Temperature, 5.0 / 9.0, 273.15 - 32 * 5.0 / 9.0);

        private Unit(string symbol, Dimension dimension, double factor, double offset = 0)
        {
            Symbol = symbol;
            Dimension = dimension;
            Factor = factor;
            Offset = offset;
        }

        public string Symbol { get; }

        public Dimension Dimension { get; }

        public double Factor { get; }

        public double Offset { get; }

        public override string ToString()
        {
            return Symbol;
        }
    }

    /// <summary>Thrown when two quantities of different dimensions meet: kilograms plus millimetres.</summary>
    public sealed class UnitMismatchException : Exception
    {
        public UnitMismatchException(Unit a, Unit b)
            : base("Cannot combine " + a.Symbol + " (" + a.Dimension + ") with " + b.Symbol + " (" + b.Dimension + ").")
        {
        }
    }
}
