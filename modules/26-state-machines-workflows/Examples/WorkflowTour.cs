using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M26.Workflows.Support;
using Xunit;

// Run with:  make examples M=26     (Windows: .\course examples 26)

namespace M26.Workflows.Examples
{
    public class WorkflowTour
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);

        private readonly ITestOutputHelper _output;

        public WorkflowTour(ITestOutputHelper output)
        {
            _output = output;
        }

        // What many code bases have instead of a state machine: a handful of flags.
        private sealed class OrderWithFlags
        {
            public bool IsReleased;
            public bool IsRunning;
            public bool IsCompleted;
        }

        [Fact]
        public void Flags_can_describe_orders_that_cannot_exist()
        {
            // Three booleans have 2 x 2 x 2 = 8 combinations. Only some of them mean anything.
            var order = new OrderWithFlags { IsReleased = false, IsRunning = true, IsCompleted = true };

            // Nothing stopped us. Running AND completed, and never released. Every method that
            // reads these flags now has to decide what that means, and each one decides differently.
            Assert.True(order.IsRunning && order.IsCompleted && !order.IsReleased);

            // An enum has exactly as many values as there are real situations.
            var states = Enum.GetValues(typeof(OrderState)).Cast<OrderState>().ToList();
            _output.WriteLine("3 flags: 8 combinations. 1 enum: " + states.Count + " states: " + string.Join(", ", states));
            Assert.Equal(6, states.Count);
        }

        [Fact]
        public void A_transition_table_is_data_so_you_can_print_it()
        {
            // Because the rules are in ONE place, a loop can list them. This prints a Mermaid
            // diagram that is guaranteed to match the code, and the buttons a screen may show.
            var arrows = 0;
            foreach (OrderState state in Enum.GetValues(typeof(OrderState)))
            {
                var allowed = new List<OrderTrigger>();
                foreach (OrderTrigger trigger in Enum.GetValues(typeof(OrderTrigger)))
                {
                    var next = OrderRules.Next(state, trigger);
                    if (next == null) continue;

                    allowed.Add(trigger);
                    arrows++;
                    _output.WriteLine("    " + state + " --> " + next + " : " + trigger);
                }

                _output.WriteLine("    %% buttons to show for " + state + ": " + (allowed.Count == 0 ? "(none, final state)" : string.Join(", ", allowed)));
            }

            Assert.Equal(8, arrows);
        }

        [Fact]
        public void Read_then_write_without_a_version_check_loses_an_update()
        {
            // Two people open the same released order. The operator starts it. The planner, still
            // looking at "Released", cancels it. Each decision was right for what that person saw.
            var state = OrderState.Released;

            var operatorSaw = state;
            var plannerSaw = state;

            state = OrderRules.Next(operatorSaw, OrderTrigger.Start).Value;     // Running
            state = OrderRules.Next(plannerSaw, OrderTrigger.Cancel).Value;     // overwrites it: Cancelled

            // The machine is running an order that the system says is cancelled.
            Assert.Equal(OrderState.Cancelled, state);

            // With a version in the WHERE clause, the second write changes no row, and the
            // planner's program gets to look again.
            var table = new FakeOrderTable();
            table.Insert("PO-1", OrderState.Released);
            var operatorRow = table.Read("PO-1");
            var plannerRow = table.Read("PO-1");

            Assert.True(table.TryUpdate("PO-1", operatorRow.Version, OrderState.Running));
            Assert.False(table.TryUpdate("PO-1", plannerRow.Version, OrderState.Cancelled));
            Assert.Equal(OrderState.Running, table.Read("PO-1").State);
        }

        [Fact]
        public async Task Progress_kept_in_a_variable_dies_with_the_process()
        {
            // The obvious way to run three steps: a loop. Where is "how far did we get" stored?
            // In the loop variable, which lives in the memory of this process.
            var reserved = 0;
            var powerIsOut = true;
            Func<Task>[] steps =
            {
                () => { reserved++; return Task.FromResult(true); },
                () => Task.FromResult(true),
                () => { if (powerIsOut) throw new InvalidOperationException("power cut"); return Task.FromResult(true); },
            };

            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                for (var i = 0; i < steps.Length; i++) await steps[i]();
            });

            // After the restart nobody knows that steps 1 and 2 were done. Start again from the top ...
            powerIsOut = false;
            for (var i = 0; i < steps.Length; i++) await steps[i]();

            // ... and the material is reserved twice. (The other choice, not starting again, leaves
            // the order half done for ever.)
            Assert.Equal(2, reserved);
        }

        [Fact]
        public void A_timer_in_memory_is_forgotten_a_time_in_a_table_is_not()
        {
            // "Wait 30 minutes, then inspect" written as  await Task.Delay(TimeSpan.FromMinutes(30))
            // waits inside this process. Deploy a new version in minute 12 and the wait is gone,
            // together with the fact that anything was waiting.

            // The durable version stores WHEN, not HOW LONG.
            var table = new FakeWorkflowTable();
            table.Insert(new WorkflowInstance("wf-1", Now.AddMinutes(30)) { StepIndex = 1 });

            // Any process, at any later time, can ask the table what is due.
            Assert.Empty(table.FindDue(Now.AddMinutes(12), 10));                  // "after the restart": not yet
            Assert.Equal(new[] { "wf-1" }, table.FindDue(Now.AddMinutes(30), 10));
            Assert.Equal(new[] { "wf-1" }, table.FindDue(Now.AddHours(9), 10));   // the server was off all night: late, but not lost
        }

        // A label printer service that remembers idempotency keys, as module 24 taught.
        private sealed class LabelPrinter
        {
            private readonly HashSet<string> _seen = new HashSet<string>();

            public int LabelsPrinted { get; private set; }

            public void Print(string idempotencyKey)
            {
                if (!_seen.Add(idempotencyKey)) return;
                LabelsPrinted++;
            }
        }

        [Fact]
        public async Task A_step_that_runs_twice_must_have_the_effect_of_running_once()
        {
            // A step can finish and the process can die before the checkpoint is written. The
            // step then runs again. That cannot be prevented, only made harmless.
            var printer = new LabelPrinter();
            var print = new Step("print label", context =>
            {
                printer.Print(context.IdempotencyKey);                          // "wf-1:print label", both times
                return StepResult.Done();
            });

            await print.ExecuteAsync(new StepContext("wf-1", "print label", 1));
            await print.ExecuteAsync(new StepContext("wf-1", "print label", 1));  // after the crash

            Assert.Equal(2, print.Executions);
            Assert.Equal(1, printer.LabelsPrinted);
            _output.WriteLine("executed " + print.Executions + " times, labels printed: " + printer.LabelsPrinted);
        }

        [Fact]
        public void Two_workers_one_row_and_a_lease()
        {
            // Two copies of the service run for availability. Both see the same due instance.
            var table = new FakeWorkflowTable();
            table.Insert(new WorkflowInstance("wf-1", Now));
            var lease = TimeSpan.FromMinutes(2);

            Assert.True(table.TryClaim("wf-1", "worker-A", Now, lease));
            Assert.False(table.TryClaim("wf-1", "worker-B", Now, lease));         // only one wins

            // While A holds it, the row is not even listed as due.
            Assert.Empty(table.FindDue(Now.AddMinutes(1), 10));

            // A dies without releasing. Nobody has to notice: the lease is a time, and it passes.
            Assert.Equal(new[] { "wf-1" }, table.FindDue(Now.AddMinutes(2), 10));
            Assert.True(table.TryClaim("wf-1", "worker-B", Now.AddMinutes(2), lease));
        }
    }
}
