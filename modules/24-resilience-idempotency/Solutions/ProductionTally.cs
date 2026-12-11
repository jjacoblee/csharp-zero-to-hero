using System.Collections.Generic;
using M24.Resilience.Support;

namespace M24.Resilience.Solutions
{
    /// <summary>
    /// Counts produced parts per machine from counter readings that arrive at least once and in
    /// any order. The message design does half the work: a reading says "my counter shows 1250"
    /// (a fact), not "I made 5 more" (a change). A fact can be received twice without harm.
    /// </summary>
    public sealed class ProductionTally
    {
        private sealed class MachineState
        {
            public long LastSequence;
            public long LastTotal;
            public long Produced;
        }

        private readonly Dictionary<string, MachineState> _machines = new Dictionary<string, MachineState>();

        // EXERCISE 6a: Apply one reading. Return true if it changed anything, false if it was ignored.
        //   - First reading ever for this machine: remember its Sequence and TotalCount as the
        //     starting point. Produced stays 0 (we do not know what was made before we listened).
        //   - Sequence not higher than the last applied one: a duplicate, or an old message that
        //     arrived late. Ignore it.
        //   - Otherwise add (TotalCount - last TotalCount) to Produced and remember the reading.
        //     If TotalCount is LOWER than the last one, the machine's counter was reset to zero
        //     (a restart): then everything on the new counter is new, so add TotalCount itself.
        public bool Apply(CounterReading reading)
        {
            if (!_machines.TryGetValue(reading.MachineId, out var state))
            {
                _machines[reading.MachineId] = new MachineState { LastSequence = reading.Sequence, LastTotal = reading.TotalCount };
                return true;
            }

            if (reading.Sequence <= state.LastSequence) return false;

            var made = reading.TotalCount >= state.LastTotal
                ? reading.TotalCount - state.LastTotal
                : reading.TotalCount;

            state.Produced += made;
            state.LastSequence = reading.Sequence;
            state.LastTotal = reading.TotalCount;
            return true;
        }

        // EXERCISE 6b: Parts produced by this machine since its first reading. Unknown machine: 0.
        public long ProducedBy(string machineId)
        {
            return _machines.TryGetValue(machineId, out var state) ? state.Produced : 0;
        }
    }
}
