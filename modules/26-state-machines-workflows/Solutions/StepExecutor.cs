using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using M26.Workflows.Support;

namespace M26.Workflows.Solutions
{
    /// <summary>
    /// Executes ONE step of an instance and writes the outcome into its row: moved on, wait until
    /// a certain time, try again at a certain time, or give up and start undoing. Nothing waits in
    /// memory. Every "later" is a time in the table.
    /// </summary>
    public sealed class StepExecutor
    {
        private readonly FakeWorkflowTable _table;
        private readonly IReadOnlyList<IWorkflowStep> _steps;
        private readonly RetrySettings _retry;

        public StepExecutor(FakeWorkflowTable table, IReadOnlyList<IWorkflowStep> steps, RetrySettings retry)
        {
            _table = table;
            _steps = steps;
            _retry = retry;
        }

        // EXERCISE 5: Execute the step at instance.StepIndex once, then Save the instance.
        // Call the step with new StepContext(instance.Id, step.Name, instance.Attempts + 1).
        //   It returns a result:
        //     StepIndex + 1, Attempts = 0, LastError = null, RunAt = now + result.Delay
        //     (a zero delay means "at once"; a delay IS the durable timer).
        //     That was the last step -> Status = Completed.
        //   It throws:
        //     Attempts + 1, LastError = the exception's Message.
        //     Attempts has reached _retry.MaxAttempts -> give up: Status = Compensating,
        //       Attempts = 0, RunAt = now. StepIndex stays (it marks where the undoing starts).
        //     Otherwise -> RunAt = now + _retry.DelayAfter(instance.Attempts).
        // Save exactly once, whatever happened. No exception from a step leaves this method.
        public async Task ExecuteAsync(WorkflowInstance instance, DateTime now)
        {
            var step = _steps[instance.StepIndex];

            try
            {
                var result = await step.ExecuteAsync(new StepContext(instance.Id, step.Name, instance.Attempts + 1)).ConfigureAwait(false);

                instance.StepIndex++;
                instance.Attempts = 0;
                instance.LastError = null;
                instance.RunAt = now + result.Delay;
                if (instance.StepIndex == _steps.Count) instance.Status = WorkflowStatus.Completed;
            }
            catch (Exception error)
            {
                instance.Attempts++;
                instance.LastError = error.Message;

                if (instance.Attempts >= _retry.MaxAttempts)
                {
                    instance.Status = WorkflowStatus.Compensating;
                    instance.Attempts = 0;
                    instance.RunAt = now;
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
