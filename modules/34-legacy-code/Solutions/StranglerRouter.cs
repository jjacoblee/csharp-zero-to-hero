using System;
using System.Collections.Generic;
using M34.LegacyCode.Support;

namespace M34.LegacyCode.Solutions
{
    /// <summary>
    /// The strangler fig: one front door, behind it the old system and the new one. Operation by
    /// operation, traffic moves to the new one, until the old one gets nothing and can be switched off.
    /// </summary>
    public sealed class StranglerRouter
    {
        private readonly ILabelHandler _legacy;
        private readonly ILabelHandler _modern;
        private readonly HashSet<string> _migrated = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _legacyCalls = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public StranglerRouter(ILabelHandler legacy, ILabelHandler modern)
        {
            _legacy = legacy;
            _modern = modern;
        }

        /// <summary>Calls the old system took since the last Migrate, per operation.</summary>
        public IReadOnlyDictionary<string, int> LegacyCallsSinceLastMove
        {
            get { return _legacyCalls; }
        }

        /// <summary>Send this operation to the new system from now on.</summary>
        public void Migrate(string operation)
        {
            _migrated.Add(operation);
            _legacyCalls.Clear();
        }

        /// <summary>Something is wrong with the new one: this operation goes back to the old system.</summary>
        public void MoveBack(string operation)
        {
            _migrated.Remove(operation);
        }

        // EXERCISE 5a: Route one request.
        //   - A migrated operation goes to the new system.
        //   - Everything else, including operations nobody has heard of, goes to the OLD system
        //     (it has always handled everything), and is counted in LegacyCallsSinceLastMove.
        public string Handle(string operation, Order order)
        {
            if (_migrated.Contains(operation)) return _modern.Handle(operation, order);

            int calls;
            _legacyCalls.TryGetValue(operation, out calls);
            _legacyCalls[operation] = calls + 1;
            return _legacy.Handle(operation, order);
        }

        // EXERCISE 5b: May the old system be switched off?
        //   - Every operation in the list is migrated, AND
        //   - the old system took no calls at all since the last Migrate. A call for an operation
        //     that is not on anybody's list (a forgotten scanner, a 2013 script) means: not yet.
        public bool CanRetireLegacy(IEnumerable<string> knownOperations)
        {
            foreach (var operation in knownOperations)
            {
                if (!_migrated.Contains(operation)) return false;
            }

            return _legacyCalls.Count == 0;
        }
    }
}
