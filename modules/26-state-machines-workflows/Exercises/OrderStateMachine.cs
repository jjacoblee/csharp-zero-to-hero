using System;
using M26.Workflows.Support;

namespace M26.Workflows.Exercises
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
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 1b: The same question for callers that consider a wrong trigger an error.
        // Return the next state, or throw InvalidTransitionException(state, trigger).
        // Use TryNext. Do not write the table twice.
        public static OrderState Next(OrderState state, OrderTrigger trigger)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
