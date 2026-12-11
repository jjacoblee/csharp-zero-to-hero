using System;
using M26.Workflows.Support;

namespace M26.Workflows.Exercises
{
    /// <summary>
    /// Applies a trigger to an order: is it allowed in this state (the table), is it allowed for
    /// THIS order right now (the guards), and then the change and its history line together.
    /// </summary>
    public static class OrderWorkflow
    {
        // EXERCISE 2: Fire a trigger at an order.
        //   1. order null -> ArgumentNullException.
        //   2. Ask OrderRules.Next(order.State, trigger). null -> throw InvalidTransitionException(order.State, trigger).
        //   3. Guards. Throw GuardFailedException (with a message a planner can act on) when
        //        Release:  PlannedQuantity is not above 0, or MaterialAvailable is false
        //        Complete: ProducedQuantity is below PlannedQuantity
        //        Cancel:   ProducedQuantity is above 0 (parts exist; they must be booked, not forgotten)
        //   4. Only now change anything: add new Transition(old state, trigger, new state, now) to
        //      order.History and set order.State.
        // An order that fails step 2 or 3 must be left exactly as it was.
        public static void Fire(ProductionOrder order, OrderTrigger trigger, DateTime now)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
