using System;
using System.Data;
using Dapper;

namespace M37.SqlPerformance.Solutions
{
    /// <summary>
    /// Three queries from a real code base that are correct and slow. Each builds the command and
    /// returns it, so that the tests can measure it. The slow versions are in Support/Models.cs.
    /// Indexes exist for all three: (MachineId, ReadAt), (Status), (MachineId, Temperature).
    /// </summary>
    public static class SargableQueries
    {
        // EXERCISE 2a: Count one machine's readings on one calendar day. The slow version:
        //     WHERE MachineId = @machineId AND DATEDIFF(DAY, ReadAt, @day) = 0
        //   wraps the column in a function, so the index on (MachineId, ReadAt) cannot jump to the
        //   day. Compare the bare column with a range instead: from the day (included) to the next
        //   day (not included).
        public static CommandDefinition CountOnDay(int machineId, DateTime day)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE MachineId = @machineId AND ReadAt >= @dayStart AND ReadAt < @nextDay;";

            return new CommandDefinition(sql, new { machineId, dayStart = day.Date, nextDay = day.Date.AddDays(1) });
        }

        // EXERCISE 2b: Count the readings with a status. The SQL is fine; the parameter is not.
        //   Dapper sends a string as nvarchar, the column is varchar, and SQL Server converts every
        //   row of the COLUMN to compare. Send it as varchar: new DbString { Value = ...,
        //   IsAnsi = true, Length = 10 }.
        public static CommandDefinition CountByStatus(string status)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE Status = @status;";

            return new CommandDefinition(sql, new { status = new DbString { Value = status, IsAnsi = true, Length = 10 } });
        }

        // EXERCISE 2c: Count one machine's readings above a temperature given in Fahrenheit. The
        //   slow version converts every row: Temperature * 9 / 5 + 32 > @fahrenheit. Convert the
        //   PARAMETER instead, once, so the column stands alone: Temperature > (@fahrenheit - 32) * 5 / 9.
        public static CommandDefinition CountHotterThanFahrenheit(int machineId, decimal fahrenheit)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE MachineId = @machineId AND Temperature > (@fahrenheit - 32) * 5 / 9;";

            return new CommandDefinition(sql, new { machineId, fahrenheit });
        }
    }
}
