using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.SqlServer;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Support
{
    // ---- Entity Framework 6 (exercise 8) -----------------------------------------------------
    // EF6 is what most .NET Framework code bases use. Its LINQ looks like EF Core's (module 10,
    // module 21 exercise 8), with a few differences that this module points out.

    /// <summary>A row of dbo.Equipment, as EF6 sees it.</summary>
    public class Equipment
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; }
        public string Level { get; set; }
    }

    /// <summary>A row of dbo.Readings, as EF6 sees it.</summary>
    public class Reading
    {
        public long Id { get; set; }
        public int MachineId { get; set; }
        public DateTime ReadAt { get; set; }
        public decimal Temperature { get; set; }
    }

    /// <summary>
    /// The EF6 context for the plant database. The tables already exist (Schema.cs creates them),
    /// so EF6 must never try to create or migrate anything: <c>SetInitializer(null)</c>.
    /// </summary>
    public class PlantContext : DbContext
    {
        private static readonly DbCompiledModel Model = BuildModel();

        static PlantContext()
        {
            Database.SetInitializer<PlantContext>(null);
        }

        private PlantContext(SqlConnection connection)
            : base(connection, Model, contextOwnsConnection: true)
        {
        }

        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<Reading> Readings { get; set; }

        /// <summary>A context for the course database. Dispose it (a <c>using</c> block).</summary>
        public static PlantContext Create(string connectionString)
        {
            return new PlantContext(new SqlConnection(connectionString));
        }

        /// <summary>
        /// A context that is never connected. It can still turn LINQ into SQL, which is all that
        /// <c>query.ToString()</c> needs. The exercise 8 tests use it to check your LINQ WITHOUT a
        /// SQL Server: a query EF6 cannot translate fails right here.
        /// </summary>
        public static PlantContext ForSqlOnly()
        {
            return new PlantContext(new SqlConnection("Server=not-used;Database=CSharpCourse_M36;Integrated Security=true"));
        }

        // The mapping is written out by hand, so that EF6 does not have to guess table names (its
        // convention would look for "dbo.Equipments") and does not ask a server which version it
        // is: "2012" means SQL Server 2012 or newer.
        private static DbCompiledModel BuildModel()
        {
            Ef6Setup.Ensure();
            var builder = new DbModelBuilder();
            builder.Entity<Equipment>().ToTable("Equipment", "dbo").HasKey(e => e.Id);
            builder.Entity<Equipment>().Property(e => e.Name).HasMaxLength(50).IsRequired();
            builder.Entity<Equipment>().Property(e => e.Level).HasMaxLength(20).IsRequired();
            builder.Entity<Reading>().ToTable("Readings", "dbo").HasKey(r => r.Id);
            builder.Entity<Reading>().Property(r => r.ReadAt).HasColumnType("datetime2").HasPrecision(0);
            builder.Entity<Reading>().Property(r => r.Temperature).HasPrecision(5, 1);
            return builder.Build(new DbProviderInfo("Microsoft.Data.SqlClient", "2012")).Compile();
        }
    }

    /// <summary>
    /// EF6 needs to know which ADO.NET provider to use. In a Framework app this usually sits in
    /// app.config or web.config (&lt;entityFramework&gt;); here it is done in code, once.
    /// </summary>
    internal static class Ef6Setup
    {
        private static readonly object Gate = new object();
        private static bool _done;

        public static void Ensure()
        {
            lock (Gate)
            {
                if (_done) return;
                DbConfiguration.SetConfiguration(new MicrosoftSqlDbConfiguration());
                _done = true;
            }
        }
    }
}
