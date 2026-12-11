using System;

namespace M25.Messaging.Support
{
    /// <summary>What one system currently believes about one production order.</summary>
    public sealed class OrderSnapshot
    {
        public OrderSnapshot(string orderNo, long version, DateTimeOffset changedAt)
        {
            OrderNo = orderNo;
            Version = version;
            ChangedAt = changedAt;
        }

        public string OrderNo { get; }

        /// <summary>Counts up with every change the OWNER of the data (the ERP) makes.</summary>
        public long Version { get; }

        public DateTimeOffset ChangedAt { get; }
    }

    public enum FixKind
    {
        /// <summary>The ERP has the order, the MES does not: send it.</summary>
        CreateInMes,

        /// <summary>Both have it, the MES has an older version: send the current one.</summary>
        UpdateMes,

        /// <summary>The MES has something the ERP does not know, or a NEWER version than the owner. A human must look.</summary>
        Investigate,
    }

    public sealed class Fix
    {
        public Fix(FixKind kind, string orderNo)
        {
            Kind = kind;
            OrderNo = orderNo;
        }

        public FixKind Kind { get; }

        public string OrderNo { get; }

        public override string ToString()
        {
            return Kind + " " + OrderNo;
        }
    }
}
