using System;
using System.Data.Entity;
using System.Linq;
using M36.AdvancedTsql.Support;

namespace M36.AdvancedTsql.Exercises
{
    /// <summary>
    /// The same kind of questions as exercises 1 to 3, in LINQ with Entity Framework 6, the way
    /// most .NET Framework code bases would ask them. Each method RETURNS the query (IQueryable)
    /// without running it: the caller adds .ToList(), and the tests can look at the SQL first.
    /// </summary>
    public static class LinqReports
    {
        // EXERCISE 8a: Per machine with readings in [start, end): its Id, Name, the number of readings
        //   and their average temperature. Ordered by MachineId. Join Readings to Equipment, group
        //   by machine Id and Name, project into new MachineAverage { ... }.
        public static IQueryable<MachineAverage> AverageTemperatures(PlantContext db, DateTime start, DateTime end)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 8b: The newest reading of every machine that has one, ordered by MachineId.
        //   Same tie rule as exercise 1: same ReadAt, the higher Id wins. Group by machine, then
        //   take the first of each group after ordering it.
        public static IQueryable<Reading> LatestReadings(PlantContext db)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 8c: For one machine, per calendar day: the day, the number of readings and the
        //   highest temperature, oldest day first.
        //   - r.ReadAt.Date works in LINQ to Objects and in EF Core, and EF6 refuses it at run time.
        //     EF6 has DbFunctions.TruncateTime(r.ReadAt) instead. It returns a DateTime? (nullable).
        public static IQueryable<DailyReadings> ReadingsPerDay(PlantContext db, int machineId)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
