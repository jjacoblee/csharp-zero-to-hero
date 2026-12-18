using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using M37.SqlPerformance.Support;
using Xunit;

namespace M37.SqlPerformance.Examples
{
    /// <summary>
    /// database/seed.sql is for people (SSMS, .\course db 37); Support/Schema.cs is what the tests
    /// run. This check, which needs no server, makes sure they say the same thing.
    /// </summary>
    public class DatabaseScripts
    {
        [Fact]
        public void The_seed_script_matches_what_the_tests_use()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "database", "seed.sql"))) dir = dir.Parent;
            Assert.True(dir != null, "database/seed.sql not found above " + AppContext.BaseDirectory);

            var text = File.ReadAllText(Path.Combine(dir.FullName, "database", "seed.sql")).Replace("\r\n", "\n");
            var batches = Regex.Split(text, @"^\s*GO\s*$", RegexOptions.Multiline)
                .Select(b => b.Trim())
                .Where(b => !IsOnlyCommentsOrUse(b))
                .ToArray();
            var expected = new[] { Schema.CreateBigTable, Schema.DropIndexes, Schema.SmallTables, Schema.SmallSeed }.Select(b => b.Replace("\r\n", "\n").Trim()).ToArray();

            Assert.Equal(expected, batches);
        }

        // The file's header comment and its USE [database] lines are not part of the schema.
        private static bool IsOnlyCommentsOrUse(string batch)
        {
            var code = string.Join("\n", batch.Split('\n').Where(l => !l.TrimStart().StartsWith("--"))).Trim();
            return code.Length == 0 || code.StartsWith("USE [");
        }
    }
}
