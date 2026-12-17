using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Exercises
{
    /// <summary>
    /// A shipment is written in the MES AND taken off the ERP's stock. Both, or neither: a
    /// shipment without a stock movement means the ERP sells parts that are already on a truck.
    /// </summary>
    public static class ShipmentPoster
    {
        // EXERCISE 2: Record the shipment in dbo.Shipments (MES) and subtract 'qty' from the
        //   product's row in dbo.ErpStock (the synonym for the ERP's stock table), in ONE
        //   transaction. Return true when both happened. Return false, with NOTHING changed, when:
        //   - the product has no stock row (the UPDATE changed 0 rows), or
        //   - there is not enough stock: the CHECK (Qty >= 0) raises error 547.
        //   The two databases are on the same server, so ONE connection and ONE ordinary
        //   transaction (connection.BeginTransaction) cover both. No TransactionScope, no MSDTC.
        //   Pass the transaction to every Dapper call.
        public static async Task<bool> PostAsync(string mesConnectionString, int orderId, string product, int qty)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
