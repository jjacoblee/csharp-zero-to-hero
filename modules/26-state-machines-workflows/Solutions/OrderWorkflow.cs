using System;
using M26.Workflows.Support;

namespace M26.Workflows.Solutions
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
            if (order == null) throw new ArgumentNullException(nameof(order));

            var next = OrderRules.Next(order.State, trigger);
            if (next == null) throw new InvalidTransitionException(order.State, trigger);

            switch (trigger)
            {
                case OrderTrigger.Release:
                    if (order.PlannedQuantity <= 0)
                    {
                        throw new GuardFailedException(order.OrderNo + " has no planned quantity.");
                    }

                    if (!order.MaterialAvailable)
                    {
                        throw new GuardFailedException("Material for " + order.OrderNo + " is not at the line yet.");
                    }

                    break;

                case OrderTrigger.Complete:
                    if (order.ProducedQuantity < order.PlannedQuantity)
                    {
                        var progress = order.ProducedQuantity + " of " + order.PlannedQuantity;
                        throw new GuardFailedException(order.OrderNo + " has produced " + progress + ".");
                    }

                    break;

                case OrderTrigger.Cancel:
                    if (order.ProducedQuantity > 0)
                    {
                        throw new GuardFailedException(order.OrderNo + " already has parts and cannot be cancelled.");
                    }

                    break;
            }

            order.History.Add(new Transition(order.State, trigger, next.Value, now));
            order.State = next.Value;
        }
    }
}
