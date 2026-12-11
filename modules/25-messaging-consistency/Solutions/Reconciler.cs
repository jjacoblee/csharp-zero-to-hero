using System;
using System.Collections.Generic;
using System.Linq;
using M25.Messaging.Support;

namespace M25.Messaging.Solutions
{
    /// <summary>
    /// The safety net of every integration: a job that runs every night (or every hour), compares
    /// what two systems believe, and lists what has to be repaired. Here the ERP OWNS production
    /// orders, and the MES holds a copy that is kept up to date by messages.
    /// </summary>
    public static class Reconciler
    {
        // EXERCISE 6: Compare the two lists by OrderNo and return the fixes, sorted by OrderNo
        //   (ordinal string order).
        //     only in the ERP                      -> CreateInMes
        //     in both, ERP version is higher       -> UpdateMes
        //     in both, same version                -> nothing: in sync
        //     in both, MES version is higher       -> Investigate (a copy cannot be ahead of its owner)
        //     only in the MES                      -> Investigate
        //   One exception: an ERP order whose ChangedAt is less than `grace` before `now` is
        //   skipped completely. Its message is probably still on the way, and "fixing" it now
        //   would only create duplicates.
        public static List<Fix> Plan(IEnumerable<OrderSnapshot> erp, IEnumerable<OrderSnapshot> mes, DateTimeOffset now, TimeSpan grace)
        {
            var erpByNo = erp.ToDictionary(order => order.OrderNo);
            var mesByNo = mes.ToDictionary(order => order.OrderNo);
            var fixes = new List<Fix>();

            foreach (var owner in erpByNo.Values)
            {
                if (now - owner.ChangedAt < grace) continue;

                if (!mesByNo.TryGetValue(owner.OrderNo, out var copy))
                {
                    fixes.Add(new Fix(FixKind.CreateInMes, owner.OrderNo));
                }
                else if (owner.Version > copy.Version)
                {
                    fixes.Add(new Fix(FixKind.UpdateMes, owner.OrderNo));
                }
                else if (owner.Version < copy.Version)
                {
                    fixes.Add(new Fix(FixKind.Investigate, owner.OrderNo));
                }
            }

            foreach (var copy in mesByNo.Values)
            {
                if (!erpByNo.ContainsKey(copy.OrderNo)) fixes.Add(new Fix(FixKind.Investigate, copy.OrderNo));
            }

            return fixes.OrderBy(fix => fix.OrderNo, StringComparer.Ordinal).ToList();
        }
    }
}
