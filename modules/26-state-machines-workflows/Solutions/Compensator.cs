using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using M26.Workflows.Support;

namespace M26.Workflows.Solutions
{
    /// <summary>
    /// The saga of module 25 with a memory. Undoes ONE completed step of an instance that is in
    /// status Compensating and saves how far the undoing has got, so that a restart in the middle
    /// of a rollback continues the rollback.
    /// </summary>
    public sealed class Compensator
    {
        private readonly FakeWorkflowTable _table;
        private readonly IReadOnlyList<IWorkflowStep> _steps;
        private readonly RetrySettings _retry;

        public Compensator(FakeWorkflowTable table, IReadOnlyList<IWorkflowStep> steps, RetrySettings retry)
        {
            _table = table;
            _steps = steps;
            _retry = retry;
        }

        // EXERCISE 6: Undo one step, then Save the instance.
        // Steps 0 to StepIndex - 1 completed. The newest of them, at StepIndex - 1, is undone first.
        //   StepIndex is already 0 -> nothing to undo: Status = Failed, Save, done.
        //   Otherwise call CompensateAsync(new StepContext(instance.Id, step.Name, instance.Attempts + 1)).
        //     It returns:  StepIndex - 1, Attempts = 0, RunAt = now. Reached 0 -> Status = Failed.
        //     It throws:   Attempts + 1, LastError = the exception's Message.
        //                  Attempts has reached _retry.MaxAttempts -> Status = NeedsAttention.
        //                  Otherwise -> RunAt = now + _retry.DelayAfter(instance.Attempts).
        // Save exactly once. No exception from a compensation leaves this method.
        public async Task CompensateAsync(WorkflowInstance instance, DateTime now)
        {
            if (instance.StepIndex == 0)
            {
                instance.Status = WorkflowStatus.Failed;
                _table.Save(instance);
                return;
            }

            var step = _steps[instance.StepIndex - 1];

            try
            {
                await step.CompensateAsync(new StepContext(instance.Id, step.Name, instance.Attempts + 1)).ConfigureAwait(false);

                instance.StepIndex--;
                instance.Attempts = 0;
                instance.RunAt = now;
                if (instance.StepIndex == 0) instance.Status = WorkflowStatus.Failed;
            }
            catch (Exception error)
            {
                instance.Attempts++;
                instance.LastError = error.Message;

                if (instance.Attempts >= _retry.MaxAttempts)
                {
                    instance.Status = WorkflowStatus.NeedsAttention;
                }
                else
                {
                    instance.RunAt = now + _retry.DelayAfter(instance.Attempts);
                }
            }

            _table.Save(instance);
        }
    }
}
