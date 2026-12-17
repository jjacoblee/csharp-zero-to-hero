using System;

namespace M38.AcrossDatabases.Support
{
    /// <summary>A production order, as the MES has it and the ERP copies it.</summary>
    public sealed class OrderRow
    {
        public int Id { get; set; }
        public string Product { get; set; }
        public int Qty { get; set; }
        public string Status { get; set; }

        public override string ToString()
        {
            return Id + " " + Product + " " + Qty + " " + Status;
        }
    }

    /// <summary>One changed order as change tracking reports it. Operation is I, U or D; for a
    /// deleted order Product, Qty and Status are null (the row is gone).</summary>
    public sealed class OrderChange
    {
        public string Operation { get; set; }
        public int Id { get; set; }
        public string Product { get; set; }
        public int? Qty { get; set; }
        public string Status { get; set; }
    }

    /// <summary>A day on which the MES and the ERP do not agree (exercise 4).</summary>
    public sealed class DayDifference
    {
        public DateTime Day { get; set; }
        public int MesCount { get; set; }
        public int MesQty { get; set; }
        public int ErpCount { get; set; }
        public int ErpQty { get; set; }

        public override string ToString()
        {
            return Day.ToString("yyyy-MM-dd") + "  MES " + MesCount + " rows / " + MesQty + " parts,  ERP " + ErpCount + " rows / " + ErpQty + " parts";
        }
    }

    /// <summary>One production record that is missing on one side, or has another quantity.
    /// A null quantity means "not there".</summary>
    public sealed class RowDifference
    {
        public int ProductionId { get; set; }
        public int? MesQty { get; set; }
        public int? ErpQty { get; set; }

        public override string ToString()
        {
            return ProductionId + ": MES " + (MesQty.HasValue ? MesQty.ToString() : "missing") + ", ERP " + (ErpQty.HasValue ? ErpQty.ToString() : "missing");
        }
    }

    /// <summary>A customer order in the ERP (exercise 6).</summary>
    public sealed class ErpOrder
    {
        public int Id { get; set; }
        public string Customer { get; set; }
        public int Qty { get; set; }
        public DateTime DueDate { get; set; }
    }

    /// <summary>How many parts the MES has produced for one order.</summary>
    public sealed class ProducedTotal
    {
        public int OrderId { get; set; }
        public int Produced { get; set; }
    }

    /// <summary>One line of the progress report: ERP data and MES data side by side.</summary>
    public sealed class OrderProgress
    {
        public int OrderId { get; set; }
        public string Customer { get; set; }
        public int Ordered { get; set; }
        public int Produced { get; set; }
        public int Remaining { get; set; }

        public override string ToString()
        {
            return OrderId + " " + Customer + " ordered " + Ordered + ", produced " + Produced + ", remaining " + Remaining;
        }
    }

    /// <summary>What a read needs (exercise 5).</summary>
    public enum Freshness
    {
        /// <summary>A few seconds old is fine: dashboards, reports, lists.</summary>
        RecentIsFine,

        /// <summary>Must include every committed write: a stock check before shipping, a balance
        /// before booking.</summary>
        MustBeCurrent,
    }

    /// <summary>Queries that work, until they do not. Kept here so that tests and examples can
    /// show what goes wrong.</summary>
    public static class KnownQueries
    {
        // Dapper turns "IN @ids" into one parameter per id: @ids1, @ids2, ... SQL Server accepts
        // at most 2,100 parameters in one request. 3,000 ids: error 8003.
        public const string LookupAllAtOnce = "SELECT Id, Customer, Qty, DueDate FROM dbo.ErpOrders WHERE Id IN @ids;";
    }
}
