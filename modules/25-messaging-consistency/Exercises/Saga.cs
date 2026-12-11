using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using M25.Messaging.Support;

namespace M25.Messaging.Exercises
{
    /// <summary>
    /// A saga: several steps in different systems that cannot share one transaction. There is no
    /// rollback, so each step brings its own "undo" (a compensation).
    /// </summary>
    public static class Saga
    {
        // EXERCISE 5: Run the steps in order.
        //   - All succeed -> SagaResult(succeeded: true, failedStep: null, error: null, no compensations).
        //   - A step throws -> stop. Compensate the steps that COMPLETED before it, newest first
        //     (the failed step itself is not compensated). Then return
        //     SagaResult(false, name of the failed step, its exception, compensated, compensationFailures).
        //   - If a compensation throws, put that step's name into compensationFailures and
        //     carry on with the remaining compensations. Never stop undoing half way.
        public static async Task<SagaResult> RunAsync(IReadOnlyList<ISagaStep> steps)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
