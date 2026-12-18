using System;
using System.Collections.Generic;
using System.Linq;
using M33.RunningPlant.Support;

namespace M33.RunningPlant.Solutions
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
            _table.Set(id, NewColumn, good);
            _table.Set(id, OldColumn, good);
        }

        // EXERCISE 3b: Read the new column; if it is still null (a row written by old code), read the old one.
        public long Load(int id)
        {
            var value = _table.Get(id, NewColumn) ?? _table.Get(id, OldColumn);
            return Convert.ToInt64(value);
        }

        // EXERCISE 3c: Copy Count into GoodCount for at most 'batchSize' rows where GoodCount is null
        //   (and Count is not). Return how many were copied; 0 means the backfill is done.
        //   Small batches: a single UPDATE of ten million rows locks the table during the night shift.
        public int Backfill(int batchSize)
        {
            var todo = _table.Ids
                .Where(id => _table.Get(id, NewColumn) == null && _table.Get(id, OldColumn) != null)
                .Take(batchSize)
                .ToList();

            foreach (var id in todo)
            {
                _table.Set(id, NewColumn, _table.Get(id, OldColumn));
            }

            return todo.Count;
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
            if (!table.Has(TransitionRepository.NewColumn)) return false;
            if (table.Ids.Any(id => table.Get(id, TransitionRepository.NewColumn) == null)) return false;
            return running.All(v => v != AppVersion.OldColumnOnly);
        }
    }
}
