using System;
using System.Collections.Concurrent;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Solutions
{
    /// <summary>
    /// The plant's SQL Server has a readable secondary (an Always On availability group replica).
    /// Reports and dashboards should read from it, to keep the primary free for the lines. The
    /// secondary is usually under a second behind, sometimes minutes (a big index rebuild, a slow
    /// network). Some reads can live with that; some cannot. This class decides, per read.
    /// </summary>
    public sealed class ConsistencyRouter
    {
        private readonly string _primary;
        private readonly string _replica;
        private readonly TimeSpan _maxLag;
        private readonly Func<DateTime> _clock;
        private readonly ConcurrentDictionary<string, DateTime> _lastWrite =
            new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        /// <param name="primary">Connection string of the primary (reads and writes).</param>
        /// <param name="replica">Connection string of the readable secondary.</param>
        /// <param name="maxLag">Above this lag the secondary is too far behind for any read.</param>
        /// <param name="clock">The current time (UTC); a fake in the tests.</param>
        public ConsistencyRouter(string primary, string replica, TimeSpan maxLag, Func<DateTime> clock)
        {
            _primary = primary;
            _replica = replica;
            _maxLag = maxLag;
            _clock = clock;
        }

        // EXERCISE 5a: Make the secondary's connection string from the primary's. With an
        //   availability group, the SAME listener name serves both: the setting
        //   ApplicationIntent=ReadOnly asks it to send the connection to a readable secondary.
        //   Use SqlConnectionStringBuilder (never string concatenation): set ApplicationIntent to
        //   ApplicationIntent.ReadOnly and keep everything else.
        public static string ReplicaConnectionString(string primaryConnectionString)
        {
            var builder = new SqlConnectionStringBuilder(primaryConnectionString)
            {
                ApplicationIntent = ApplicationIntent.ReadOnly,
            };
            return builder.ConnectionString;
        }

        // EXERCISE 5b: Remember that 'session' (a user, an operator station, a request chain) has
        //   just written to the primary, at the current time of the clock. A null or empty session
        //   is ignored. Called from many threads at once.
        public void RecordWrite(string session)
        {
            if (string.IsNullOrEmpty(session)) return;
            _lastWrite[session] = _clock();
        }

        // EXERCISE 5c: Choose the connection string for one read. The primary when:
        //   - the read must be current (Freshness.MustBeCurrent), or
        //   - the lag is unknown (null): assume the worst, or
        //   - the lag is above maxLag, or
        //   - this session wrote recently: no longer ago than the lag. The secondary is 'lag'
        //     behind, so it does not have that write yet ("read your own writes").
        //   Otherwise the replica.
        public string ChooseFor(string session, Freshness freshness, TimeSpan? replicaLag)
        {
            if (freshness == Freshness.MustBeCurrent) return _primary;
            if (replicaLag == null || replicaLag.Value > _maxLag) return _primary;

            DateTime wroteAt;
            if (!string.IsNullOrEmpty(session)
                && _lastWrite.TryGetValue(session, out wroteAt)
                && _clock() - wroteAt <= replicaLag.Value)
            {
                return _primary;
            }

            return _replica;
        }
    }
}
