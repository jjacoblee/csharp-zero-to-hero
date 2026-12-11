using M26.Workflows.Support;

namespace M26.Workflows.Solutions
{
    /// <summary>
    /// The life of a production order as a state machine: a fixed list of states, a fixed list of
    /// triggers, and ONE place that says which trigger leads from which state to which.
    /// </summary>
    public static class OrderStateMachine
    {
        // EXERCISE 1a: The transition table, as a switch on the state with a switch on the trigger inside.
        //   Planned   --Release-->  Released        Planned  --Cancel--> Cancelled
        //   Released  --Start---->  Running         Released --Cancel--> Cancelled
        //   Running   --Pause---->  Paused          Running  --Complete--> Completed
        //   Paused    --Resume--->  Running         Paused   --Cancel--> Cancelled
        //   Completed and Cancelled are final: nothing leads out of them.
        // Return true and set 'next' for a pair in the table. For every other pair return false
        // and set 'next' to the unchanged state.
        public static bool TryNext(OrderState state, OrderTrigger trigger, out OrderState next)
        {
            switch (state)
            {
                case OrderState.Planned:
                    switch (trigger)
                    {
                        case OrderTrigger.Release: next = OrderState.Released; return true;
                        case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
                    }

                    break;

                case OrderState.Released:
                    switch (trigger)
                    {
                        case OrderTrigger.Start: next = OrderState.Running; return true;
                        case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
                    }

                    break;

                case OrderState.Running:
                    switch (trigger)
                    {
                        case OrderTrigger.Pause: next = OrderState.Paused; return true;
                        case OrderTrigger.Complete: next = OrderState.Completed; return true;
                    }

                    break;

                case OrderState.Paused:
                    switch (trigger)
                    {
                        case OrderTrigger.Resume: next = OrderState.Running; return true;
                        case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
                    }

                    break;
            }

            next = state;
            return false;
        }

        // EXERCISE 1b: The same question for callers that consider a wrong trigger an error.
        // Return the next state, or throw InvalidTransitionException(state, trigger).
        // Use TryNext. Do not write the table twice.
        public static OrderState Next(OrderState state, OrderTrigger trigger)
        {
            OrderState next;
            if (!TryNext(state, trigger, out next)) throw new InvalidTransitionException(state, trigger);
            return next;
        }
    }
}
