using System.Collections.Generic;
using System.Linq;
using M36.AdvancedTsql.Support;

namespace M36.AdvancedTsql.Solutions
{
    /// <summary>Work orders live in the ERP database, lab results in the quality system. One report.</summary>
    public static class ReportJoiner
    {
        // EXERCISE 7: One OrderQuality per work order, in the order of 'orders', with the number of
        //   passed and failed lab results for it, and a Status:
        //     no results -> "not tested", any failed -> "blocked", else -> "released".
        //   - The two systems write order numbers differently ("PO-1002" and "po-1002 "). Match them
        //     after Trim() and ToUpperInvariant(). Write that once, in Key().
        //   - Results for orders that are not in the list are ignored.
        //   - Read 'results' ONCE, into a lookup (ToLookup), then find each order's results in it.
        //     A Where(...) over all results for every order is 50,000 x 200,000 comparisons.
        public static List<OrderQuality> Combine(IEnumerable<WorkOrder> orders, IEnumerable<LabResult> results)
        {
            var resultsByOrder = results.ToLookup(r => Key(r.OrderNo));
            var report = new List<OrderQuality>();

            foreach (var order in orders)
            {
                var passed = 0;
                var failed = 0;
                foreach (var result in resultsByOrder[Key(order.OrderNo)])
                {
                    if (result.Passed) passed++;
                    else failed++;
                }

                var status = passed + failed == 0 ? "not tested"
                           : failed > 0 ? "blocked"
                           : "released";
                report.Add(new OrderQuality(order.OrderNo, order.Product, passed, failed, status));
            }

            return report;
        }

        private static string Key(string orderNo)
        {
            return orderNo.Trim().ToUpperInvariant();
        }
    }
}
