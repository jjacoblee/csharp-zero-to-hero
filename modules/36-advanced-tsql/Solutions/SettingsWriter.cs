using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Solutions
{
    /// <summary>Save a machine's settings from a screen or a file: some new, some changed, some not.</summary>
    public static class SettingsWriter
    {
        // EXERCISE 5: Save every (name, value) pair of 'settings' for one machine, in ONE round
        //   trip, however many there are, and report what happened.
        //   - Put the pairs in a DataTable with the columns Name and Value, and send it as ONE
        //     parameter of the table type dbo.SettingList: .AsTableValuedParameter("dbo.SettingList").
        //   - In one transaction: UPDATE the rows that exist and whose value really differs, then
        //     INSERT the ones that do not exist yet. Count each with @@ROWCOUNT.
        //   - Two saves at the same moment must not both insert: lock what you read with
        //     WITH (UPDLOCK, HOLDLOCK).
        //   - "On" and "ON" are different values. The default collation says they are equal, so
        //     compare with COLLATE Latin1_General_BIN2.
        //   - Settings that are not in the list stay as they are. This is not a "replace all".
        public static async Task<SaveResult> SaveAsync(string connectionString, int machineId, IDictionary<string, string> settings)
        {
            var rows = new DataTable();
            rows.Columns.Add("Name", typeof(string));
            rows.Columns.Add("Value", typeof(string));
            foreach (var pair in settings)
            {
                rows.Rows.Add(pair.Key, pair.Value);
            }

            const string sql = @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

UPDATE s
SET    s.Value = r.Value
FROM   dbo.MachineSettings AS s WITH (UPDLOCK, HOLDLOCK)
JOIN   @rows AS r ON r.Name = s.Name
WHERE  s.MachineId = @machineId
  AND  s.Value <> r.Value COLLATE Latin1_General_BIN2;
DECLARE @updated int = @@ROWCOUNT;

INSERT INTO dbo.MachineSettings (MachineId, Name, Value)
SELECT @machineId, r.Name, r.Value
FROM   @rows AS r
WHERE  NOT EXISTS (SELECT 1
                   FROM dbo.MachineSettings AS s WITH (UPDLOCK, HOLDLOCK)
                   WHERE s.MachineId = @machineId AND s.Name = r.Name);
DECLARE @inserted int = @@ROWCOUNT;

COMMIT TRANSACTION;

SELECT @inserted AS Inserted,
       @updated  AS Updated,
       (SELECT COUNT(*) FROM @rows) - @inserted - @updated AS Unchanged;";

            using (var connection = new SqlConnection(connectionString))
            {
                return await connection.QuerySingleAsync<SaveResult>(
                    sql, new { machineId, rows = rows.AsTableValuedParameter("dbo.SettingList") }).ConfigureAwait(false);
            }
        }
    }
}
