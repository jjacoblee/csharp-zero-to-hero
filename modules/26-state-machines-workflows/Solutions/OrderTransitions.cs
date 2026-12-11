using System;
using System.Collections.Generic;
using M26.Workflows.Support;

namespace M26.Workflows.Solutions
{
    /// <summary>
    /// A state machine whose state lives in a database row that other people change too. Reading
    /// the state and writing the new one are two separate moments, so the write must check that
    /// nothing happened in between.
    /// </summary>
    public sealed class OrderTransitions
    {
        private readonly FakeOrderTable _table;
        private readonly int _maxAttempts;

        public OrderTransitions(FakeOrderTable table, int maxAttempts = 3)
        {
            _table = table;
            _maxAttempts = maxAttempts;
        }

        // EXERCISE 3: Apply a trigger to the stored order and return the new state.
        // Up to _maxAttempts times:
        //   1. Read the row. null -> KeyNotFoundException.
        //   2. OrderRules.Next(row.State, trigger). null -> InvalidTransitionException(row.State, trigger).
        //   3. _table.TryUpdate(orderNo, row.Version, next). true -> return next.
        //      false means somebody changed the row after you read it: go round again, from
        //      step 1. The trigger may no longer be allowed, and step 2 will then say so.
        // Still no luck after _maxAttempts -> ConcurrencyException.
        public OrderState Apply(string orderNo, OrderTrigger trigger)
        {
            for (var attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                var row = _table.Read(orderNo);
                if (row == null) throw new KeyNotFoundException("There is no order " + orderNo + ".");

                var next = OrderRules.Next(row.State, trigger);
                if (next == null) throw new InvalidTransitionException(row.State, trigger);

                if (_table.TryUpdate(orderNo, row.Version, next.Value)) return next.Value;
            }

            throw new ConcurrencyException("Order " + orderNo + " kept changing. Gave up.");
        }
    }
}
