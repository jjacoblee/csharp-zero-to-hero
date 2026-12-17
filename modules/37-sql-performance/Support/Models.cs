using System;
using System.Collections.Generic;

namespace M37.SqlPerformance.Support
{
    /// <summary>Exercise 1: what one query cost.</summary>
    public sealed class Measurement
    {
        public int Rows { get; set; }
        /// <summary>Logical reads per table, as STATISTICS IO reported them.</summary>
        public Dictionary<string, long> ReadsPerTable { get; set; } = new Dictionary<string, long>();
        /// <summary>The sum of all tables' logical reads.</summary>
        public long LogicalReads { get; set; }
        public TimeSpan Elapsed { get; set; }

        public override string ToString() => Rows + " rows, " + LogicalReads + " logical reads, " + Elapsed.TotalMilliseconds.ToString("0") + " ms";
    }

    /// <summary>The dashboard query of exercise 3, and the slow queries of exercise 2, as they
    /// were found in the code base. The tests measure them to compare with your versions.</summary>
    public static class KnownQueries
    {
        public const string Dashboard = @"
SELECT ReadAt, Temperature
FROM dbo.Readings
WHERE MachineId = @machineId AND ReadAt >= @from
ORDER BY ReadAt;";

        public const string SlowCountOnDay = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE MachineId = @machineId AND DATEDIFF(DAY, ReadAt, @day) = 0;";

        // Dapper sends a C# string as nvarchar(4000). Status is varchar(10).
        public const string SlowCountByStatus = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE Status = @status;";

        public const string SlowCountHotterThanFahrenheit = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE MachineId = @machineId AND Temperature * 9 / 5 + 32 > @fahrenheit;";
    }
}
