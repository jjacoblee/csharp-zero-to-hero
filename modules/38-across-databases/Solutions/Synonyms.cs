using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Solutions
{
    /// <summary>
    /// The MES reads two ERP tables. The ERP database is called CSharpCourse_M38_Erp here,
    /// ERP_TEST on the test server and ERP_PROD in the plant. Code that writes
    /// [ERP_PROD].dbo.Stock in its SQL must be edited for every environment. Code that writes
    /// dbo.ErpStock works everywhere, once a synonym says where dbo.ErpStock really is.
    /// </summary>
    public static class Synonyms
    {
        /// <summary>The ERP tables the MES uses. dbo.Erp + name points at [erpDatabase].dbo. + name.</summary>
        public static readonly string[] Tables = { "Stock", "Postings" };

        private static readonly Regex PlainName = new Regex(@"^[A-Za-z_][A-Za-z0-9_]{0,127}$");

        // EXERCISE 1a: Point the synonyms dbo.ErpStock and dbo.ErpPostings (in the MES database)
        //   at [erpDatabase].dbo.Stock and [erpDatabase].dbo.Postings. Run it again with another
        //   name: they move.
        //   - A database name cannot be a parameter, so it is pasted into the SQL. Accept only a
        //     plain name (letters, digits, underscore; not starting with a digit), else throw
        //     ArgumentException BEFORE touching the server. Anything else could be SQL injection.
        //   - For each table: DROP SYNONYM IF EXISTS dbo.ErpX; CREATE SYNONYM dbo.ErpX FOR [db].dbo.X;
        //   - All of it in one transaction, so nobody ever sees one synonym moved and not the other.
        public static async Task PointAtAsync(string mesConnectionString, string erpDatabase)
        {
            if (erpDatabase == null || !PlainName.IsMatch(erpDatabase))
            {
                throw new ArgumentException("Not a plain database name: " + erpDatabase, nameof(erpDatabase));
            }

            var sql = new StringBuilder();
            foreach (var table in Tables)
            {
                sql.Append("DROP SYNONYM IF EXISTS dbo.Erp").Append(table).Append(";\n");
                sql.Append("CREATE SYNONYM dbo.Erp").Append(table)
                   .Append(" FOR [").Append(erpDatabase).Append("].dbo.").Append(table).Append(";\n");
            }

            using (var connection = new SqlConnection(mesConnectionString))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                using (var transaction = connection.BeginTransaction())
                {
                    await connection.ExecuteAsync(sql.ToString(), transaction: transaction).ConfigureAwait(false);
                    transaction.Commit();
                }
            }
        }

        // EXERCISE 1b: Where does a synonym point? Return its target as SQL Server stores it, e.g.
        //   "[CSharpCourse_M38_Erp].[dbo].[Stock]", or null when there is no such synonym. For the
        //   'is the test server really reading the test ERP?' question.
        //   - sys.synonyms has one row per synonym: name, schema_id and base_object_name.
        //   - The synonym name IS a value here, so it is a parameter, not pasted.
        public static async Task<string> TargetOfAsync(string mesConnectionString, string synonym)
        {
            const string sql = @"
SELECT base_object_name
FROM sys.synonyms
WHERE name = @synonym AND schema_id = SCHEMA_ID(N'dbo');";

            using (var connection = new SqlConnection(mesConnectionString))
            {
                return await connection.QuerySingleOrDefaultAsync<string>(sql, new { synonym }).ConfigureAwait(false);
            }
        }
    }
}
