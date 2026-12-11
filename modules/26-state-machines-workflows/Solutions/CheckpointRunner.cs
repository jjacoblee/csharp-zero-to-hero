using System.Collections.Generic;
using System.Threading.Tasks;
using M26.Workflows.Support;

namespace M26.Workflows.Solutions
{
    /// <summary>
    /// Runs the steps of a workflow and writes down, after EVERY step, how far it has got. A
    /// process that starts after a crash reads that note and carries on from there.
    /// </summary>
    public sealed class CheckpointRunner
    {
        private readonly FakeWorkflowTable _table;
        private readonly IReadOnlyList<IWorkflowStep> _steps;

        public CheckpointRunner(FakeWorkflowTable table, IReadOnlyList<IWorkflowStep> steps)
        {
            _table = table;
            _steps = steps;
        }

        // EXERCISE 4: Run the instance from where it stands to the end.
        //   - Load the instance from the table. Never assume it starts at step 0.
        //   - While its Status is Running: execute the step at StepIndex with
        //     new StepContext(instance.Id, step.Name, 1), then add 1 to StepIndex. If that was the
        //     last step, set Status to Completed. Then Save: one save per step, the checkpoint.
        //   - Catch nothing. An exception here plays the role of the process dying, and the
        //     table must then show the last step that was SAVED.
        public async Task RunAsync(string instanceId)
        {
            var instance = _table.Load(instanceId);

            while (instance.Status == WorkflowStatus.Running)
            {
                var step = _steps[instance.StepIndex];
                await step.ExecuteAsync(new StepContext(instance.Id, step.Name, 1)).ConfigureAwait(false);

                instance.StepIndex++;
                if (instance.StepIndex == _steps.Count) instance.Status = WorkflowStatus.Completed;

                _table.Save(instance);
            }
        }
    }
}
