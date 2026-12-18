using System;
using System.Collections.Generic;
using System.Linq;
using M33.RunningPlant.Support;

namespace M33.RunningPlant.Exercises
{
    /// <summary>
    /// Renaming a column (Count to GoodCount) while 20 programs in 4 plants use the table, without
    /// stopping any of them. Three releases instead of one:
    ///   EXPAND:   add GoodCount (nullable). Old code does not notice.
    ///   MIGRATE:  release this transition code everywhere (writes both, reads new-then-old); backfill old rows.
    ///   CONTRACT: when every program runs the transition code or newer and every row is filled, drop Count.
    /// </summary>
    public sealed class TransitionRepository
    {
        public const string OldColumn = "Count";
        public const string NewColumn = "GoodCount";

        private readonly FakeTable _table;

        public TransitionRepository(FakeTable table)
        {
            _table = table;
        }

        // EXERCISE 3a: Write BOTH columns, so that old code still reads the right value.
        public void Save(int id, long good)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 3b: Read the new column; if it is still null (a row written by old code), read the old one.
        public long Load(int id)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 3c: Copy Count into GoodCount for at most 'batchSize' rows where GoodCount is null
        //   (and Count is not). Return how many were copied; 0 means the backfill is done.
        //   Small batches: a single UPDATE of ten million rows locks the table during the night shift.
        public int Backfill(int batchSize)
        {
            throw new NotImplementedException("TODO");
        }
    }

    public static class ExpandContract
    {
        // EXERCISE 3d: Is it safe to drop the old column now? Only if ALL of these hold:
        //   - the new column exists;
        //   - no row has GoodCount null;
        //   - no running program is still AppVersion.OldColumnOnly.
        public static bool CanContract(FakeTable table, IEnumerable<AppVersion> running)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
