using System;

namespace M36.AdvancedTsql.Support
{
    // The shapes that the exercises return. Plain classes with settable properties, so that Dapper
    // (and EF6, in exercise 8) can fill them by column name: a column called MachineId goes into
    // the property MachineId. C# 7.3 has no records; ToString() makes test failures readable.

    /// <summary>Exercise 1: the newest reading of one machine. ReadAt and Temperature are null
    /// for a machine that has never sent a reading.</summary>
    public sealed class LatestReading
    {
        public int MachineId { get; set; }
        public string MachineName { get; set; }
        public DateTime? ReadAt { get; set; }
        public decimal? Temperature { get; set; }

        public override string ToString() => MachineId + " " + MachineName + " " + ReadAt + " " + Temperature;
    }

    /// <summary>Exercise 2: parts made between two counter samples, and the total so far.</summary>
    public sealed class CounterInterval
    {
        public DateTime FromTime { get; set; }
        public DateTime ToTime { get; set; }
        public int Parts { get; set; }
        public int RunningTotal { get; set; }

        public override string ToString() => FromTime.ToString("HH:mm") + "-" + ToTime.ToString("HH:mm") + " " + Parts + " (" + RunningTotal + ")";
    }

    /// <summary>Exercise 3: how long one machine was not running inside a time window.</summary>
    public sealed class Downtime
    {
        public int MachineId { get; set; }
        public int DownSeconds { get; set; }
        public int Stops { get; set; }

        public override string ToString() => MachineId + ": " + DownSeconds + " s in " + Stops + " stops";
    }

    /// <summary>Exercise 4: one node of the equipment tree, with its place in it.</summary>
    public sealed class EquipmentNode
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Level { get; set; }
        public int Depth { get; set; }
        public string Path { get; set; }

        public override string ToString() => Path + " (depth " + Depth + ")";
    }

    /// <summary>Exercise 5: what saving a list of settings did.</summary>
    public sealed class SaveResult
    {
        public int Inserted { get; set; }
        public int Updated { get; set; }
        public int Unchanged { get; set; }

        public override string ToString() => Inserted + " inserted, " + Updated + " updated, " + Unchanged + " unchanged";
    }

    /// <summary>Exercise 6: one version of a recipe, and the time (UTC) it was the current one.</summary>
    public sealed class RecipeVersion
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal TargetTemp { get; set; }
        public int MixSeconds { get; set; }
        public string ChangedBy { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }

        public override string ToString() => Name + " " + TargetTemp + " °C, " + MixSeconds + " s, by " + ChangedBy + ", " + ValidFrom.ToString("HH:mm:ss.fff") + " to " + ValidTo.ToString("HH:mm:ss.fff");
    }

    // ---- Exercise 7: two systems, combined in C# ---------------------------------------------

    /// <summary>A work order, from the ERP database.</summary>
    public sealed class WorkOrder
    {
        public WorkOrder(string orderNo, string product, int quantity)
        {
            OrderNo = orderNo;
            Product = product;
            Quantity = quantity;
        }

        public string OrderNo { get; }
        public string Product { get; }
        public int Quantity { get; }
    }

    /// <summary>A lab result, from the quality system (another server, or a CSV export).</summary>
    public sealed class LabResult
    {
        public LabResult(string orderNo, string test, bool passed)
        {
            OrderNo = orderNo;
            Test = test;
            Passed = passed;
        }

        public string OrderNo { get; }
        public string Test { get; }
        public bool Passed { get; }
    }

    /// <summary>One line of the combined report.</summary>
    public sealed class OrderQuality
    {
        public OrderQuality(string orderNo, string product, int passed, int failed, string status)
        {
            OrderNo = orderNo;
            Product = product;
            Passed = passed;
            Failed = failed;
            Status = status;
        }

        public string OrderNo { get; }
        public string Product { get; }
        public int Passed { get; }
        public int Failed { get; }
        /// <summary>"released" (tested, nothing failed), "blocked" (a test failed) or "not tested".</summary>
        public string Status { get; }

        public override string ToString() => OrderNo + " " + Product + " " + Passed + "/" + Failed + " " + Status;
    }

    // ---- Exercise 8: results of the EF6 queries ------------------------------------------------

    public sealed class MachineAverage
    {
        public int MachineId { get; set; }
        public string MachineName { get; set; }
        public int Count { get; set; }
        public decimal Average { get; set; }

        public override string ToString() => MachineId + " " + MachineName + " " + Count + " avg " + Average;
    }

    public sealed class DailyReadings
    {
        public DateTime Day { get; set; }
        public int Count { get; set; }
        public decimal Highest { get; set; }

        public override string ToString() => Day.ToString("yyyy-MM-dd") + " " + Count + " max " + Highest;
    }
}
