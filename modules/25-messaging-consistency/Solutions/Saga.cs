using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using M25.Messaging.Support;

namespace M25.Messaging.Solutions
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
            var completed = new Stack<ISagaStep>();

            foreach (var step in steps)
            {
                try
                {
                    await step.ExecuteAsync().ConfigureAwait(false);
                    completed.Push(step);
                }
                catch (Exception error)
                {
                    var compensated = new List<string>();
                    var failures = new List<string>();

                    while (completed.Count > 0)
                    {
                        var done = completed.Pop();
                        try
                        {
                            await done.CompensateAsync().ConfigureAwait(false);
                            compensated.Add(done.Name);
                        }
                        catch (Exception)
                        {
                            failures.Add(done.Name);
                        }
                    }

                    return new SagaResult(false, step.Name, error, compensated, failures);
                }
            }

            return new SagaResult(true, null, null, new List<string>(), new List<string>());
        }
    }
}
