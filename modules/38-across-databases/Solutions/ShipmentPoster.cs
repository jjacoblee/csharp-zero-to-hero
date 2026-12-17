using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Solutions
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
            using (var connection = new SqlConnection(mesConnectionString))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await connection.ExecuteAsync(
                            "INSERT dbo.Shipments (OrderId, Product, Qty) VALUES (@orderId, @product, @qty);",
                            new { orderId, product, qty }, transaction).ConfigureAwait(false);

                        var updated = await connection.ExecuteAsync(
                            "UPDATE dbo.ErpStock SET Qty = Qty - @qty WHERE Product = @product;",
                            new { product, qty }, transaction).ConfigureAwait(false);

                        if (updated != 1)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch (SqlException ex) when (ex.Number == 547)
                    {
                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }
    }
}
