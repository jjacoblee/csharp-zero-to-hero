using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Solutions
{
    /// <summary>
    /// The progress report needs MES data (parts produced per order) and ERP data (customer,
    /// quantity ordered). On two servers, one SQL statement cannot join them (short of a linked
    /// server; see the README). The usual answer: query each side for exactly what is needed,
    /// and join in C#.
    /// </summary>
    public static class RemoteLookup
    {
        /// <summary>Ids per query. Well under SQL Server's limit of 2,100 parameters per request.</summary>
        public const int ChunkSize = 1000;

        // EXERCISE 6a: Fetch the ERP orders with these ids, as a dictionary by id. Ids that do not
        //   exist are simply not in it.
        //   - Each id once (the MES list has repeats).
        //   - No ids: return an empty dictionary WITHOUT opening a connection.
        //   - Dapper turns "WHERE Id IN @ids" into one parameter per id, and SQL Server refuses
        //     more than 2,100 (error 8003). Query ChunkSize ids at a time, on one connection.
        public static async Task<Dictionary<int, ErpOrder>> GetOrdersAsync(string erpConnectionString, IEnumerable<int> ids)
        {
            var unique = ids.Distinct().ToList();
            var orders = new Dictionary<int, ErpOrder>();
            if (unique.Count == 0) return orders;

            using (var connection = new SqlConnection(erpConnectionString))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                for (var start = 0; start < unique.Count; start += ChunkSize)
                {
                    var chunk = unique.Skip(start).Take(ChunkSize).ToList();
                    var rows = await connection.QueryAsync<ErpOrder>(
                        "SELECT Id, Customer, Qty, DueDate FROM dbo.ErpOrders WHERE Id IN @chunk;", new { chunk }).ConfigureAwait(false);
                    foreach (var order in rows)
                    {
                        orders[order.Id] = order;
                    }
                }
            }

            return orders;
        }
    }

    public static class ProgressReport
    {
        public const string NotInErp = "(not in ERP)";

        // EXERCISE 6b: Join the two sides in C#: one line per produced order, sorted by order id.
        //   - Customer and Ordered come from the ERP order. An order the ERP does not know is still
        //     listed: Customer "(not in ERP)" (the constant NotInErp), Ordered 0. Missing data is
        //     shown, never silently dropped.
        //   - Produced is the sum for that order (the MES list may have several totals per order).
        //   - Remaining = Ordered - Produced, never below 0.
        public static List<OrderProgress> Build(IEnumerable<ProducedTotal> produced, IDictionary<int, ErpOrder> orders)
        {
            var lines = new List<OrderProgress>();
            foreach (var group in produced.GroupBy(p => p.OrderId).OrderBy(g => g.Key))
            {
                ErpOrder order;
                var known = orders.TryGetValue(group.Key, out order);
                var done = group.Sum(p => p.Produced);
                var ordered = known ? order.Qty : 0;

                lines.Add(new OrderProgress
                {
                    OrderId = group.Key,
                    Customer = known ? order.Customer : NotInErp,
                    Ordered = ordered,
                    Produced = done,
                    Remaining = Math.Max(0, ordered - done),
                });
            }

            return lines;
        }
    }
}
