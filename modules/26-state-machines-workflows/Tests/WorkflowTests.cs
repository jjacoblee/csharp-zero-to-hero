using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M26.Workflows.Support;
using Xunit;
#if USE_SOLUTIONS
using M26.Workflows.Solutions;
#else
using M26.Workflows.Exercises;
#endif

namespace M26.Workflows.Tests
{
    public class Ex1_TransitionTableTests
    {
        [Theory]
        [InlineData(OrderState.Planned, OrderTrigger.Release, OrderState.Released)]
        [InlineData(OrderState.Planned, OrderTrigger.Cancel, OrderState.Cancelled)]
        [InlineData(OrderState.Released, OrderTrigger.Start, OrderState.Running)]
        [InlineData(OrderState.Released, OrderTrigger.Cancel, OrderState.Cancelled)]
        [InlineData(OrderState.Running, OrderTrigger.Pause, OrderState.Paused)]
        [InlineData(OrderState.Running, OrderTrigger.Complete, OrderState.Completed)]
        [InlineData(OrderState.Paused, OrderTrigger.Resume, OrderState.Running)]
        [InlineData(OrderState.Paused, OrderTrigger.Cancel, OrderState.Cancelled)]
        public void Ex1_Every_arrow_of_the_diagram_is_allowed(OrderState from, OrderTrigger trigger, OrderState to)
        {
            OrderState next;
            Assert.True(OrderStateMachine.TryNext(from, trigger, out next));
            Assert.Equal(to, next);
        }

        [Theory]
        [InlineData(OrderState.Planned, OrderTrigger.Start)]
        [InlineData(OrderState.Planned, OrderTrigger.Complete)]
        [InlineData(OrderState.Released, OrderTrigger.Release)]
        [InlineData(OrderState.Released, OrderTrigger.Pause)]
        [InlineData(OrderState.Running, OrderTrigger.Cancel)]
        [InlineData(OrderState.Running, OrderTrigger.Start)]
        [InlineData(OrderState.Paused, OrderTrigger.Complete)]
        [InlineData(OrderState.Paused, OrderTrigger.Pause)]
        public void Ex1_What_is_not_in_the_diagram_is_refused_and_the_state_stays(OrderState from, OrderTrigger trigger)
        {
            OrderState next;
            Assert.False(OrderStateMachine.TryNext(from, trigger, out next));
            Assert.Equal(from, next);
        }

        [Fact]
        public void Ex1_Nothing_leads_out_of_a_final_state()
        {
            foreach (var final in new[] { OrderState.Completed, OrderState.Cancelled })
            {
                foreach (OrderTrigger trigger in Enum.GetValues(typeof(OrderTrigger)))
                {
                    OrderState next;
                    Assert.False(OrderStateMachine.TryNext(final, trigger, out next));
                    Assert.Equal(final, next);
                }
            }
        }

        [Fact]
        public void Ex1_The_switch_agrees_with_the_table_in_Support_for_all_36_pairs()
        {
            foreach (OrderState state in Enum.GetValues(typeof(OrderState)))
            {
                foreach (OrderTrigger trigger in Enum.GetValues(typeof(OrderTrigger)))
                {
                    OrderState next;
                    var allowed = OrderStateMachine.TryNext(state, trigger, out next);
                    var expected = OrderRules.Next(state, trigger);

                    Assert.Equal(expected.HasValue, allowed);
                    Assert.Equal(expected ?? state, next);
                }
            }
        }

        [Fact]
        public void Ex1_Next_returns_the_new_state()
        {
            Assert.Equal(OrderState.Running, OrderStateMachine.Next(OrderState.Released, OrderTrigger.Start));
        }

        [Fact]
        public void Ex1_Next_throws_for_a_trigger_that_is_not_allowed_and_says_which()
        {
            var error = Assert.Throws<InvalidTransitionException>(() => OrderStateMachine.Next(OrderState.Completed, OrderTrigger.Start));

            Assert.Equal(OrderState.Completed, error.State);
            Assert.Equal(OrderTrigger.Start, error.Trigger);
            Assert.Equal("Cannot Start an order that is Completed.", error.Message);
        }

        [Fact]
        public void Ex1_A_whole_life_from_planned_to_completed()
        {
            var state = OrderState.Planned;
            foreach (var trigger in new[] { OrderTrigger.Release, OrderTrigger.Start, OrderTrigger.Pause, OrderTrigger.Resume, OrderTrigger.Complete })
            {
                state = OrderStateMachine.Next(state, trigger);
            }

            Assert.Equal(OrderState.Completed, state);
        }
    }

    public class Ex2_GuardsAndHistoryTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);

        private static ProductionOrder Order(OrderState state = OrderState.Planned, int planned = 100, int produced = 0, bool material = true)
        {
            return new ProductionOrder("PO-1", planned) { State = state, ProducedQuantity = produced, MaterialAvailable = material };
        }

        [Fact]
        public void Ex2_A_null_order_is_refused()
        {
            Assert.Throws<ArgumentNullException>(() => OrderWorkflow.Fire(null, OrderTrigger.Release, Now));
        }

        [Fact]
        public void Ex2_An_allowed_trigger_changes_the_state()
        {
            var order = Order();

            OrderWorkflow.Fire(order, OrderTrigger.Release, Now);

            Assert.Equal(OrderState.Released, order.State);
        }

        [Fact]
        public void Ex2_Every_change_writes_one_history_line()
        {
            var order = Order();

            OrderWorkflow.Fire(order, OrderTrigger.Release, Now);

            var line = Assert.Single(order.History);
            Assert.Equal(OrderState.Planned, line.From);
            Assert.Equal(OrderTrigger.Release, line.Trigger);
            Assert.Equal(OrderState.Released, line.To);
            Assert.Equal(Now, line.At);
        }

        [Fact]
        public void Ex2_A_trigger_that_the_table_does_not_allow_throws_and_changes_nothing()
        {
            var order = Order(OrderState.Completed, produced: 100);

            var error = Assert.Throws<InvalidTransitionException>(() => OrderWorkflow.Fire(order, OrderTrigger.Start, Now));

            Assert.Equal(OrderState.Completed, error.State);
            Assert.Equal(OrderState.Completed, order.State);
            Assert.Empty(order.History);
        }

        [Fact]
        public void Ex2_Release_needs_material_at_the_line()
        {
            var order = Order(material: false);

            Assert.Throws<GuardFailedException>(() => OrderWorkflow.Fire(order, OrderTrigger.Release, Now));

            Assert.Equal(OrderState.Planned, order.State);
            Assert.Empty(order.History);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Ex2_Release_needs_a_planned_quantity(int planned)
        {
            var order = Order(planned: planned);

            Assert.Throws<GuardFailedException>(() => OrderWorkflow.Fire(order, OrderTrigger.Release, Now));

            Assert.Equal(OrderState.Planned, order.State);
        }

        [Fact]
        public void Ex2_Complete_is_refused_while_parts_are_missing()
        {
            var order = Order(OrderState.Running, planned: 100, produced: 99);

            var error = Assert.Throws<GuardFailedException>(() => OrderWorkflow.Fire(order, OrderTrigger.Complete, Now));

            Assert.Contains("99", error.Message);
            Assert.Equal(OrderState.Running, order.State);
            Assert.Empty(order.History);
        }

        [Theory]
        [InlineData(100)]
        [InlineData(104)]
        public void Ex2_Complete_works_once_the_quantity_is_reached(int produced)
        {
            var order = Order(OrderState.Running, planned: 100, produced: produced);

            OrderWorkflow.Fire(order, OrderTrigger.Complete, Now);

            Assert.Equal(OrderState.Completed, order.State);
        }

        [Fact]
        public void Ex2_An_order_with_parts_cannot_be_cancelled()
        {
            var order = Order(OrderState.Paused, produced: 12);

            Assert.Throws<GuardFailedException>(() => OrderWorkflow.Fire(order, OrderTrigger.Cancel, Now));

            Assert.Equal(OrderState.Paused, order.State);
        }

        [Fact]
        public void Ex2_An_order_without_parts_can_be_cancelled()
        {
            var order = Order(OrderState.Paused);

            OrderWorkflow.Fire(order, OrderTrigger.Cancel, Now);

            Assert.Equal(OrderState.Cancelled, order.State);
        }

        [Fact]
        public void Ex2_The_table_is_asked_before_the_guards()
        {
            // "Complete" is not possible from Planned at all. That is the error to report, not the missing parts.
            var order = Order(OrderState.Planned, produced: 0);

            Assert.Throws<InvalidTransitionException>(() => OrderWorkflow.Fire(order, OrderTrigger.Complete, Now));
        }

        [Fact]
        public void Ex2_Triggers_without_a_guard_just_work()
        {
            var order = Order(OrderState.Released);

            OrderWorkflow.Fire(order, OrderTrigger.Start, Now);
            OrderWorkflow.Fire(order, OrderTrigger.Pause, Now.AddMinutes(10));
            OrderWorkflow.Fire(order, OrderTrigger.Resume, Now.AddMinutes(25));

            Assert.Equal(OrderState.Running, order.State);
            Assert.Equal(
                new[] { "Released -Start-> Running", "Running -Pause-> Paused", "Paused -Resume-> Running" },
                order.History.Select(line => line.ToString()).ToArray());
            Assert.Equal(Now.AddMinutes(25), order.History[2].At);
        }
    }

    public class Ex3_StoredStateTests
    {
        private readonly FakeOrderTable _table = new FakeOrderTable();

        [Fact]
        public void Ex3_The_new_state_is_stored_and_returned()
        {
            _table.Insert("PO-1", OrderState.Planned);

            var state = new OrderTransitions(_table).Apply("PO-1", OrderTrigger.Release);

            Assert.Equal(OrderState.Released, state);
            Assert.Equal(OrderState.Released, _table.Read("PO-1").State);
        }

        [Fact]
        public void Ex3_Every_update_raises_the_version()
        {
            _table.Insert("PO-1", OrderState.Planned);
            var transitions = new OrderTransitions(_table);

            transitions.Apply("PO-1", OrderTrigger.Release);
            transitions.Apply("PO-1", OrderTrigger.Start);

            Assert.Equal(3, _table.Read("PO-1").Version);
        }

        [Fact]
        public void Ex3_An_unknown_order_is_an_error()
        {
            Assert.Throws<KeyNotFoundException>(() => new OrderTransitions(_table).Apply("PO-404", OrderTrigger.Release));
        }

        [Fact]
        public void Ex3_A_trigger_that_is_not_allowed_writes_nothing()
        {
            _table.Insert("PO-1", OrderState.Completed);

            Assert.Throws<InvalidTransitionException>(() => new OrderTransitions(_table).Apply("PO-1", OrderTrigger.Start));

            Assert.Equal(0, _table.UpdateAttempts);
            Assert.Equal(1, _table.Read("PO-1").Version);
        }

        [Fact]
        public void Ex3_Without_interference_it_is_one_read_and_one_update()
        {
            _table.Insert("PO-1", OrderState.Planned);

            new OrderTransitions(_table).Apply("PO-1", OrderTrigger.Release);

            Assert.Equal(1, _table.ReadCount);
            Assert.Equal(1, _table.UpdateAttempts);
        }

        [Fact]
        public void Ex3_When_somebody_got_in_first_it_reads_again_and_retries()
        {
            // We want to pause a running order. Between our read and our update, a colleague pauses
            // and resumes it: the state is "Running" again, but the row is not the one we read.
            _table.Insert("PO-1", OrderState.Running);
            var interfered = false;
            _table.BeforeUpdate = table =>
            {
                if (interfered) return;
                interfered = true;
                table.ChangeBehindYourBack("PO-1", OrderState.Running);
            };

            var state = new OrderTransitions(_table).Apply("PO-1", OrderTrigger.Pause);

            Assert.Equal(OrderState.Paused, state);
            Assert.Equal(OrderState.Paused, _table.Read("PO-1").State);
            Assert.Equal(2, _table.UpdateAttempts);
        }

        [Fact]
        public void Ex3_After_a_conflict_the_rules_are_checked_against_the_NEW_state()
        {
            // We want to cancel a released order. A moment earlier the operator starts it.
            // Cancelling a running order is not allowed, and the retry must notice that.
            _table.Insert("PO-1", OrderState.Released);
            var interfered = false;
            _table.BeforeUpdate = table =>
            {
                if (interfered) return;
                interfered = true;
                table.ChangeBehindYourBack("PO-1", OrderState.Running);
            };

            var error = Assert.Throws<InvalidTransitionException>(() => new OrderTransitions(_table).Apply("PO-1", OrderTrigger.Cancel));

            Assert.Equal(OrderState.Running, error.State);
            Assert.Equal(OrderState.Running, _table.Read("PO-1").State);
        }

        [Fact]
        public void Ex3_It_gives_up_after_the_allowed_number_of_attempts()
        {
            _table.Insert("PO-1", OrderState.Running);
            _table.BeforeUpdate = table => table.ChangeBehindYourBack("PO-1", OrderState.Running);   // every single time

            Assert.Throws<ConcurrencyException>(() => new OrderTransitions(_table, maxAttempts: 3).Apply("PO-1", OrderTrigger.Pause));

            Assert.Equal(3, _table.UpdateAttempts);
            Assert.Equal(OrderState.Running, _table.Read("PO-1").State);
        }

        [Fact]
        public void Ex3_Two_users_press_Start_and_only_one_wins()
        {
            _table.Insert("PO-1", OrderState.Released);
            var transitions = new OrderTransitions(_table);

            Assert.Equal(OrderState.Running, transitions.Apply("PO-1", OrderTrigger.Start));
            Assert.Throws<InvalidTransitionException>(() => transitions.Apply("PO-1", OrderTrigger.Start));
        }
    }

    public class Ex4_CheckpointTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);

        private readonly FakeWorkflowTable _table = new FakeWorkflowTable();
        private readonly List<string> _log = new List<string>();

        private Step Logging(string name, Func<bool> crash = null)
        {
            return new Step(name, context =>
            {
                if (crash != null && crash()) throw new InvalidOperationException("power cut during " + name);
                _log.Add(name);
                return StepResult.Done();
            });
        }

        [Fact]
        public async Task Ex4_All_steps_run_in_order_and_the_instance_is_completed()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var steps = new[] { Logging("reserve"), Logging("print"), Logging("confirm") };

            await new CheckpointRunner(_table, steps).RunAsync("wf-1");

            Assert.Equal(new[] { "reserve", "print", "confirm" }, _log);
            var stored = _table.Load("wf-1");
            Assert.Equal(WorkflowStatus.Completed, stored.Status);
            Assert.Equal(3, stored.StepIndex);
        }

        [Fact]
        public async Task Ex4_There_is_one_checkpoint_per_step()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var steps = new[] { Logging("reserve"), Logging("print"), Logging("confirm") };

            await new CheckpointRunner(_table, steps).RunAsync("wf-1");

            Assert.Equal(3, _table.SaveCount);
        }

        [Fact]
        public async Task Ex4_After_a_crash_the_table_shows_the_last_completed_step()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var steps = new[] { Logging("reserve"), Logging("print"), Logging("confirm", crash: () => true) };

            await Assert.ThrowsAsync<InvalidOperationException>(() => new CheckpointRunner(_table, steps).RunAsync("wf-1"));

            var stored = _table.Load("wf-1");
            Assert.Equal(WorkflowStatus.Running, stored.Status);
            Assert.Equal(2, stored.StepIndex);
        }

        [Fact]
        public async Task Ex4_A_new_process_resumes_and_does_not_repeat_finished_steps()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var powerIsOut = true;
            var reserve = Logging("reserve");
            var print = Logging("print");
            var confirm = Logging("confirm", crash: () => powerIsOut);
            var steps = new[] { reserve, print, confirm };

            await Assert.ThrowsAsync<InvalidOperationException>(() => new CheckpointRunner(_table, steps).RunAsync("wf-1"));

            powerIsOut = false;
            await new CheckpointRunner(_table, steps).RunAsync("wf-1");      // a NEW runner: nothing in memory survives

            Assert.Equal(1, reserve.Executions);
            Assert.Equal(1, print.Executions);
            Assert.Equal(2, confirm.Executions);
            Assert.Equal(new[] { "reserve", "print", "confirm" }, _log);
            Assert.Equal(WorkflowStatus.Completed, _table.Load("wf-1").Status);
        }

        [Fact]
        public async Task Ex4_It_starts_where_the_table_says_not_at_zero()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now) { StepIndex = 1 });
            var steps = new[] { Logging("reserve"), Logging("print"), Logging("confirm") };

            await new CheckpointRunner(_table, steps).RunAsync("wf-1");

            Assert.Equal(new[] { "print", "confirm" }, _log);
        }

        [Fact]
        public async Task Ex4_A_crash_between_the_step_and_its_checkpoint_repeats_that_one_step_with_the_same_key()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var reserve = Logging("reserve");
            var print = Logging("print");
            var steps = new[] { reserve, print };

            _table.FailNextSave = true;                                       // the step ran, the checkpoint did not get written
            await Assert.ThrowsAsync<InvalidOperationException>(() => new CheckpointRunner(_table, steps).RunAsync("wf-1"));
            Assert.Equal(0, _table.Load("wf-1").StepIndex);

            await new CheckpointRunner(_table, steps).RunAsync("wf-1");

            Assert.Equal(2, reserve.Executions);                              // at least once, not exactly once
            Assert.Equal(1, print.Executions);
            Assert.Equal("wf-1:reserve", reserve.Contexts[0].IdempotencyKey);
            Assert.Equal(reserve.Contexts[0].IdempotencyKey, reserve.Contexts[1].IdempotencyKey);
        }

        [Fact]
        public async Task Ex4_A_completed_instance_is_left_alone()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now) { StepIndex = 2, Status = WorkflowStatus.Completed });
            var steps = new[] { Logging("reserve"), Logging("print") };

            await new CheckpointRunner(_table, steps).RunAsync("wf-1");

            Assert.Empty(_log);
            Assert.Equal(0, _table.SaveCount);
        }

        [Fact]
        public async Task Ex4_Each_step_is_told_which_instance_and_which_step_it_is()
        {
            _table.Insert(new WorkflowInstance("wf-7", Now));
            var print = Logging("print");

            await new CheckpointRunner(_table, new[] { print }).RunAsync("wf-7");

            var context = Assert.Single(print.Contexts);
            Assert.Equal("wf-7", context.InstanceId);
            Assert.Equal("print", context.StepName);
        }
    }

    public class Ex5_RetriesAndTimersTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);
        private static readonly RetrySettings Retry = new RetrySettings(4, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(5));

        private readonly FakeWorkflowTable _table = new FakeWorkflowTable();

        private static Step Failing(string name, string message = "MES did not answer")
        {
            return new Step(name, context => { throw new TimeoutException(message); });
        }

        private WorkflowInstance Insert(int stepIndex = 0, int attempts = 0)
        {
            var instance = new WorkflowInstance("wf-1", Now) { StepIndex = stepIndex, Attempts = attempts };
            _table.Insert(instance);
            return _table.Load("wf-1");
        }

        [Fact]
        public async Task Ex5_A_successful_step_moves_the_instance_on()
        {
            var instance = Insert();
            var steps = new[] { new Step("reserve"), new Step("print") };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(1, stored.StepIndex);
            Assert.Equal(WorkflowStatus.Running, stored.Status);
            Assert.Equal(Now, stored.RunAt);
        }

        [Fact]
        public async Task Ex5_It_executes_exactly_one_step_per_call()
        {
            var instance = Insert();
            var reserve = new Step("reserve");
            var print = new Step("print");

            await new StepExecutor(_table, new[] { reserve, print }, Retry).ExecuteAsync(instance, Now);

            Assert.Equal(1, reserve.Executions);
            Assert.Equal(0, print.Executions);
        }

        [Fact]
        public async Task Ex5_The_last_step_completes_the_instance()
        {
            var instance = Insert(stepIndex: 1);
            var steps = new[] { new Step("reserve"), new Step("print") };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(WorkflowStatus.Completed, stored.Status);
            Assert.Equal(2, stored.StepIndex);
        }

        [Fact]
        public async Task Ex5_A_step_that_asks_for_a_wait_sets_a_durable_timer()
        {
            var instance = Insert();
            var steps = new[] { new Step("apply coating", context => StepResult.DoneThenWait(TimeSpan.FromMinutes(30))), new Step("inspect") };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(1, stored.StepIndex);                               // the coating step is done ...
            Assert.Equal(Now.AddMinutes(30), stored.RunAt);                  // ... and "inspect" is not due for half an hour
            Assert.Equal(WorkflowStatus.Running, stored.Status);
        }

        [Fact]
        public async Task Ex5_A_failed_step_stays_where_it_is_and_gets_a_next_attempt_time()
        {
            var instance = Insert();
            var steps = new[] { Failing("reserve"), new Step("print") };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(0, stored.StepIndex);
            Assert.Equal(1, stored.Attempts);
            Assert.Equal("MES did not answer", stored.LastError);
            Assert.Equal(Now.AddSeconds(10), stored.RunAt);
            Assert.Equal(WorkflowStatus.Running, stored.Status);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 20)]
        [InlineData(2, 40)]
        public async Task Ex5_The_wait_doubles_with_every_failure(int failuresSoFar, int expectedSeconds)
        {
            var instance = Insert(attempts: failuresSoFar);

            await new StepExecutor(_table, new[] { Failing("reserve") }, Retry).ExecuteAsync(instance, Now);

            Assert.Equal(Now.AddSeconds(expectedSeconds), _table.Load("wf-1").RunAt);
        }

        [Fact]
        public async Task Ex5_The_wait_is_capped()
        {
            var patient = new RetrySettings(20, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(5));
            var instance = Insert(attempts: 9);

            await new StepExecutor(_table, new[] { Failing("reserve") }, patient).ExecuteAsync(instance, Now);

            Assert.Equal(Now.AddMinutes(5), _table.Load("wf-1").RunAt);
        }

        [Fact]
        public async Task Ex5_The_step_is_told_which_attempt_this_is()
        {
            var instance = Insert(attempts: 2);
            var reserve = new Step("reserve");

            await new StepExecutor(_table, new[] { reserve }, Retry).ExecuteAsync(instance, Now);

            Assert.Equal(3, reserve.Contexts[0].Attempt);
            Assert.Equal("wf-1:reserve", reserve.Contexts[0].IdempotencyKey);
        }

        [Fact]
        public async Task Ex5_Success_after_failures_clears_the_attempt_counter_and_the_error()
        {
            var instance = Insert(attempts: 2);
            instance.LastError = "MES did not answer";
            var steps = new[] { new Step("reserve"), new Step("print") };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(0, stored.Attempts);
            Assert.Null(stored.LastError);
        }

        [Fact]
        public async Task Ex5_After_the_last_attempt_it_gives_up_and_starts_undoing()
        {
            var instance = Insert(stepIndex: 2, attempts: 3);                 // three failures so far, four allowed
            var steps = new[] { new Step("reserve"), new Step("print"), Failing("confirm", "ERP rejected the order") };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(WorkflowStatus.Compensating, stored.Status);
            Assert.Equal(2, stored.StepIndex);                               // marks where the undoing starts
            Assert.Equal(0, stored.Attempts);                                // a fresh counter for the undo
            Assert.Equal(Now, stored.RunAt);
            Assert.Equal("ERP rejected the order", stored.LastError);
        }

        [Fact]
        public async Task Ex5_It_saves_exactly_once_whether_the_step_worked_or_not()
        {
            var instance = Insert();
            await new StepExecutor(_table, new[] { new Step("reserve"), new Step("print") }, Retry).ExecuteAsync(instance, Now);
            Assert.Equal(1, _table.SaveCount);

            instance = _table.Load("wf-1");
            await new StepExecutor(_table, new[] { new Step("reserve"), Failing("print") }, Retry).ExecuteAsync(instance, Now);
            Assert.Equal(2, _table.SaveCount);
        }

        [Fact]
        public async Task Ex5_Nothing_waits_in_memory_a_new_executor_continues_from_the_row()
        {
            Insert();
            var mesIsDown = true;
            var reserve = new Step("reserve", context =>
            {
                if (mesIsDown) throw new TimeoutException("MES did not answer");
                return StepResult.Done();
            });
            var steps = new[] { reserve };

            await new StepExecutor(_table, steps, Retry).ExecuteAsync(_table.Load("wf-1"), Now);
            var due = _table.Load("wf-1").RunAt;
            Assert.Equal(Now.AddSeconds(10), due);

            mesIsDown = false;                                                // "the service restarted", ten seconds later
            await new StepExecutor(_table, steps, Retry).ExecuteAsync(_table.Load("wf-1"), due);

            Assert.Equal(WorkflowStatus.Completed, _table.Load("wf-1").Status);
            Assert.Equal(2, reserve.Contexts[1].Attempt);
        }
    }

    public class Ex6_CompensationTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);
        private static readonly RetrySettings Retry = new RetrySettings(3, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(5));

        private readonly FakeWorkflowTable _table = new FakeWorkflowTable();
        private readonly List<string> _undone = new List<string>();

        private Step Undoable(string name, Func<bool> fail = null)
        {
            return new Step(name, null, context =>
            {
                if (fail != null && fail()) throw new TimeoutException("warehouse did not answer");
                _undone.Add(name);
            });
        }

        private WorkflowInstance Insert(int stepIndex, int attempts = 0)
        {
            _table.Insert(new WorkflowInstance("wf-1", Now) { Status = WorkflowStatus.Compensating, StepIndex = stepIndex, Attempts = attempts });
            return _table.Load("wf-1");
        }

        [Fact]
        public async Task Ex6_It_undoes_the_newest_completed_step_not_the_failed_one()
        {
            var instance = Insert(stepIndex: 2);                              // steps 0 and 1 completed, step 2 failed
            var steps = new[] { Undoable("reserve"), Undoable("book machine"), Undoable("confirm") };

            await new Compensator(_table, steps, Retry).CompensateAsync(instance, Now);

            Assert.Equal(new[] { "book machine" }, _undone);
            var stored = _table.Load("wf-1");
            Assert.Equal(1, stored.StepIndex);
            Assert.Equal(WorkflowStatus.Compensating, stored.Status);
            Assert.Equal(Now, stored.RunAt);
        }

        [Fact]
        public async Task Ex6_Call_by_call_it_walks_back_to_the_start_and_ends_as_Failed()
        {
            Insert(stepIndex: 2);
            var steps = new[] { Undoable("reserve"), Undoable("book machine"), Undoable("confirm") };
            var compensator = new Compensator(_table, steps, Retry);

            await compensator.CompensateAsync(_table.Load("wf-1"), Now);
            await compensator.CompensateAsync(_table.Load("wf-1"), Now);

            Assert.Equal(new[] { "book machine", "reserve" }, _undone);
            var stored = _table.Load("wf-1");
            Assert.Equal(0, stored.StepIndex);
            Assert.Equal(WorkflowStatus.Failed, stored.Status);
        }

        [Fact]
        public async Task Ex6_Nothing_completed_means_nothing_to_undo()
        {
            var instance = Insert(stepIndex: 0);                              // the very first step failed
            var reserve = Undoable("reserve");

            await new Compensator(_table, new[] { reserve }, Retry).CompensateAsync(instance, Now);

            Assert.Equal(0, reserve.Compensations);
            Assert.Equal(WorkflowStatus.Failed, _table.Load("wf-1").Status);
            Assert.Equal(1, _table.SaveCount);
        }

        [Fact]
        public async Task Ex6_The_progress_of_the_undo_survives_a_restart()
        {
            Insert(stepIndex: 3);
            var a = Undoable("a");
            var b = Undoable("b");
            var c = Undoable("c");
            var steps = new[] { a, b, c };

            await new Compensator(_table, steps, Retry).CompensateAsync(_table.Load("wf-1"), Now);    // undoes c, then "the process dies"
            await new Compensator(_table, steps, Retry).CompensateAsync(_table.Load("wf-1"), Now);    // a new process
            await new Compensator(_table, steps, Retry).CompensateAsync(_table.Load("wf-1"), Now);

            Assert.Equal(new[] { "c", "b", "a" }, _undone);
            Assert.Equal(1, c.Compensations);
            Assert.Equal(WorkflowStatus.Failed, _table.Load("wf-1").Status);
        }

        [Fact]
        public async Task Ex6_A_failed_undo_is_retried_later_with_backoff()
        {
            var instance = Insert(stepIndex: 1);
            var steps = new[] { Undoable("reserve", fail: () => true) };

            await new Compensator(_table, steps, Retry).CompensateAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(1, stored.StepIndex);                               // still to be undone
            Assert.Equal(1, stored.Attempts);
            Assert.Equal("warehouse did not answer", stored.LastError);
            Assert.Equal(Now.AddSeconds(10), stored.RunAt);
            Assert.Equal(WorkflowStatus.Compensating, stored.Status);
        }

        [Fact]
        public async Task Ex6_The_wait_doubles_for_undos_too()
        {
            var instance = Insert(stepIndex: 1, attempts: 1);

            await new Compensator(_table, new[] { Undoable("reserve", fail: () => true) }, Retry).CompensateAsync(instance, Now);

            Assert.Equal(Now.AddSeconds(20), _table.Load("wf-1").RunAt);
        }

        [Fact]
        public async Task Ex6_An_undo_that_keeps_failing_is_handed_to_a_person()
        {
            var instance = Insert(stepIndex: 1, attempts: 2);                 // two failures so far, three allowed

            await new Compensator(_table, new[] { Undoable("reserve", fail: () => true) }, Retry).CompensateAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(WorkflowStatus.NeedsAttention, stored.Status);
            Assert.Equal(1, stored.StepIndex);                               // it still says exactly what is not undone
            Assert.Equal("warehouse did not answer", stored.LastError);
        }

        [Fact]
        public async Task Ex6_Success_after_a_failed_undo_resets_the_counter()
        {
            var instance = Insert(stepIndex: 2, attempts: 2);
            var steps = new[] { Undoable("reserve"), Undoable("book machine") };

            await new Compensator(_table, steps, Retry).CompensateAsync(instance, Now);

            var stored = _table.Load("wf-1");
            Assert.Equal(0, stored.Attempts);
            Assert.Equal(1, stored.StepIndex);
        }

        [Fact]
        public async Task Ex6_The_undo_gets_the_same_idempotency_key_as_the_step_had()
        {
            var instance = Insert(stepIndex: 1);
            StepContext seen = null;
            var reserve = new Step("reserve", null, context => seen = context);

            await new Compensator(_table, new[] { reserve }, Retry).CompensateAsync(instance, Now);

            Assert.Equal("wf-1:reserve", seen.IdempotencyKey);
            Assert.Equal(1, seen.Attempt);
        }

        [Fact]
        public async Task Ex6_It_saves_exactly_once_per_call()
        {
            var instance = Insert(stepIndex: 2);
            var steps = new[] { Undoable("reserve"), Undoable("book machine", fail: () => true) };

            await new Compensator(_table, steps, Retry).CompensateAsync(instance, Now);

            Assert.Equal(1, _table.SaveCount);
        }
    }

    public class Ex7_PollerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);
        private static readonly TimeSpan Lease = TimeSpan.FromMinutes(2);

        private readonly FakeWorkflowTable _table = new FakeWorkflowTable();
        private readonly List<string> _advanced = new List<string>();

        private WorkflowPoller Poller(string worker = "worker-A", int batchSize = 10, Func<WorkflowInstance, DateTime, Task> advance = null)
        {
            return new WorkflowPoller(_table, worker, Lease, batchSize, advance ?? Record);
        }

        private Task Record(WorkflowInstance instance, DateTime now)
        {
            _advanced.Add(instance.Id);
            return Task.FromResult(true);
        }

        [Fact]
        public async Task Ex7_Due_instances_are_advanced_and_counted()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now.AddMinutes(-2)));
            _table.Insert(new WorkflowInstance("wf-2", Now.AddMinutes(-1)));

            var count = await Poller().RunDueAsync(Now);

            Assert.Equal(2, count);
            Assert.Equal(new[] { "wf-1", "wf-2" }, _advanced);
        }

        [Fact]
        public async Task Ex7_An_instance_whose_timer_has_not_run_out_is_left_alone()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now.AddMinutes(30)));

            Assert.Equal(0, await Poller().RunDueAsync(Now));
            Assert.Equal(0, await Poller().RunDueAsync(Now.AddMinutes(29)));
            Assert.Equal(1, await Poller().RunDueAsync(Now.AddMinutes(30)));
        }

        [Fact]
        public async Task Ex7_Finished_instances_are_never_picked_up()
        {
            _table.Insert(new WorkflowInstance("done", Now) { Status = WorkflowStatus.Completed });
            _table.Insert(new WorkflowInstance("failed", Now) { Status = WorkflowStatus.Failed });
            _table.Insert(new WorkflowInstance("stuck", Now) { Status = WorkflowStatus.NeedsAttention });
            _table.Insert(new WorkflowInstance("undoing", Now) { Status = WorkflowStatus.Compensating });

            await Poller().RunDueAsync(Now);

            Assert.Equal(new[] { "undoing" }, _advanced);
        }

        [Fact]
        public async Task Ex7_It_takes_at_most_one_batch_per_round()
        {
            for (var i = 1; i <= 5; i++) _table.Insert(new WorkflowInstance("wf-" + i, Now.AddMinutes(-10 + i)));

            var count = await Poller(batchSize: 2).RunDueAsync(Now);

            Assert.Equal(2, count);
            Assert.Equal(new[] { "wf-1", "wf-2" }, _advanced);                // the ones waiting longest
        }

        [Fact]
        public async Task Ex7_The_claim_is_held_while_the_work_runs_and_released_afterwards()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            string holderDuringWork = null;

            await Poller(advance: (instance, now) =>
            {
                holderDuringWork = _table.LockedBy("wf-1", now);
                return Task.FromResult(true);
            }).RunDueAsync(Now);

            Assert.Equal("worker-A", holderDuringWork);
            Assert.Null(_table.LockedBy("wf-1", Now));
        }

        [Fact]
        public async Task Ex7_An_instance_that_another_worker_claimed_in_the_meantime_is_skipped()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            _table.Insert(new WorkflowInstance("wf-2", Now));

            // While worker A handles wf-1, worker B claims wf-2. A found both in its query, but must not touch wf-2.
            var count = await Poller(advance: (instance, now) =>
            {
                _advanced.Add(instance.Id);
                if (instance.Id == "wf-1") Assert.True(_table.TryClaim("wf-2", "worker-B", now, Lease));
                return Task.FromResult(true);
            }).RunDueAsync(Now);

            Assert.Equal(1, count);
            Assert.Equal(new[] { "wf-1" }, _advanced);
            Assert.Equal("worker-B", _table.LockedBy("wf-2", Now));
        }

        [Fact]
        public async Task Ex7_The_instance_is_loaded_after_the_claim_so_it_is_fresh()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var first = true;
            var seen = new List<int>();

            Func<WorkflowInstance, DateTime, Task> advance = (instance, now) =>
            {
                seen.Add(instance.StepIndex);
                if (first)
                {
                    first = false;
                    instance.StepIndex = 5;
                    _table.Save(instance);
                }

                return Task.FromResult(true);
            };

            await Poller(advance: advance).RunDueAsync(Now);
            await Poller(advance: advance).RunDueAsync(Now);

            Assert.Equal(new[] { 0, 5 }, seen);
        }

        [Fact]
        public async Task Ex7_One_broken_instance_does_not_stop_the_round()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now.AddMinutes(-3)));
            _table.Insert(new WorkflowInstance("wf-2", Now.AddMinutes(-2)));
            _table.Insert(new WorkflowInstance("wf-3", Now.AddMinutes(-1)));

            var count = await Poller(advance: (instance, now) =>
            {
                if (instance.Id == "wf-2") throw new InvalidOperationException("a bug in the engine");
                _advanced.Add(instance.Id);
                return Task.FromResult(true);
            }).RunDueAsync(Now);

            Assert.Equal(2, count);
            Assert.Equal(new[] { "wf-1", "wf-3" }, _advanced);
        }

        [Fact]
        public async Task Ex7_A_broken_instance_keeps_its_claim_until_the_lease_runs_out()
        {
            _table.Insert(new WorkflowInstance("wf-1", Now));
            var broken = true;
            Func<WorkflowInstance, DateTime, Task> advance = (instance, now) =>
            {
                if (broken) throw new InvalidOperationException("the process died here");
                _advanced.Add(instance.Id);
                return Task.FromResult(true);
            };

            Assert.Equal(0, await Poller("worker-A", advance: advance).RunDueAsync(Now));
            Assert.Equal("worker-A", _table.LockedBy("wf-1", Now));

            broken = false;
            Assert.Equal(0, await Poller("worker-B", advance: advance).RunDueAsync(Now.AddMinutes(1)));     // lease still valid
            Assert.Equal(1, await Poller("worker-B", advance: advance).RunDueAsync(Now.AddMinutes(2)));     // lease ran out: B takes over
            Assert.Equal(new[] { "wf-1" }, _advanced);
        }

        [Fact]
        public async Task Ex7_The_whole_engine_a_workflow_with_a_timer_runs_to_the_end()
        {
            // This test needs exercises 5, 6 and 7 together.
            var log = new List<string>();
            var steps = new IWorkflowStep[]
            {
                new Step("apply coating", context => { log.Add("coat"); return StepResult.DoneThenWait(TimeSpan.FromMinutes(30)); }),
                new Step("inspect", context => { log.Add("inspect"); return StepResult.Done(); }),
                new Step("report to ERP", context => { log.Add("report"); return StepResult.Done(); }),
            };
            _table.Insert(new WorkflowInstance("wf-1", Now));

            var clock = Now;
            for (var tick = 0; tick < 40 && _table.Load("wf-1").Status == WorkflowStatus.Running; tick++)
            {
                await Engine(steps).RunDueAsync(clock);                       // a brand-new engine every minute: restarts cost nothing
                if (tick == 10) Assert.Equal(new[] { "coat" }, log);           // ten minutes in: still curing
                clock = clock.AddMinutes(1);
            }

            Assert.Equal(new[] { "coat", "inspect", "report" }, log);
            Assert.Equal(WorkflowStatus.Completed, _table.Load("wf-1").Status);
        }

        [Fact]
        public async Task Ex7_The_whole_engine_a_step_that_fails_for_good_is_rolled_back()
        {
            // This test needs exercises 5, 6 and 7 together.
            var log = new List<string>();
            var steps = new IWorkflowStep[]
            {
                new Step("reserve", context => { log.Add("reserve"); return StepResult.Done(); }, context => log.Add("undo reserve")),
                new Step("book machine", context => { log.Add("book"); return StepResult.Done(); }, context => log.Add("undo book")),
                new Step("confirm to ERP", context => { log.Add("confirm, attempt " + context.Attempt); throw new TimeoutException("ERP is down"); }),
            };
            _table.Insert(new WorkflowInstance("wf-1", Now));

            var clock = Now;
            for (var tick = 0; tick < 600; tick++)
            {
                var status = _table.Load("wf-1").Status;
                if (status != WorkflowStatus.Running && status != WorkflowStatus.Compensating) break;
                await Engine(steps).RunDueAsync(clock);
                clock = clock.AddSeconds(5);
            }

            Assert.Equal(
                new[] { "reserve", "book", "confirm, attempt 1", "confirm, attempt 2", "confirm, attempt 3", "undo book", "undo reserve" },
                log);
            var stored = _table.Load("wf-1");
            Assert.Equal(WorkflowStatus.Failed, stored.Status);
            Assert.Equal("ERP is down", stored.LastError);
        }

        private WorkflowPoller Engine(IReadOnlyList<IWorkflowStep> steps)
        {
            var retry = new RetrySettings(3, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(5));
            var executor = new StepExecutor(_table, steps, retry);
            var compensator = new Compensator(_table, steps, retry);

            return new WorkflowPoller(_table, "worker-A", Lease, 10, (instance, now) =>
                instance.Status == WorkflowStatus.Compensating
                    ? compensator.CompensateAsync(instance, now)
                    : executor.ExecuteAsync(instance, now));
        }
    }
}
