using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Exercises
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
            throw new NotImplementedException("TODO");
        }
    }
}
