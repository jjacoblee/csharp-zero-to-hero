using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M32.FailSafe.Support;
using Xunit;
#if USE_SOLUTIONS
using M32.FailSafe.Solutions;
#else
using M32.FailSafe.Exercises;
#endif

namespace M32.FailSafe.Tests
{
    internal static class Wait
    {
        // Every await in these tests has a limit. A wrong answer is a red test, never a test run that hangs.
        public static async Task<T> Soon<T>(Task<T> task, int seconds = 5)
        {
            var first = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
            Assert.True(first == task, "The call did not finish within " + seconds + " seconds.");
            return await task;
        }
    }

    internal static class Cultures
    {
        public static readonly CultureInfo English = new CultureInfo("en-US");
        public static readonly CultureInfo German = new CultureInfo("de-DE");
    }

    public class Ex1_SetpointGuardTests
    {
        // Oven temperature: 20 to 250 °C, at most 30 °C per change.
        private static SetpointGuard Oven()
        {
            return new SetpointGuard(new SetpointLimits("Oven temperature", 20, 250, 30));
        }

        [Fact]
        public void Ex1_A_number_in_the_operators_own_culture_is_read()
        {
            double value;
            Assert.True(SetpointGuard.TryParse("150.5", Cultures.English, out value));
            Assert.Equal(150.5, value);
            Assert.True(SetpointGuard.TryParse("150,5", Cultures.German, out value));
            Assert.Equal(150.5, value);
        }

        [Fact]
        public void Ex1_A_comma_on_an_English_screen_is_refused_not_read_as_a_thousands_separator()
        {
            double value;
            Assert.False(SetpointGuard.TryParse("150,0", Cultures.English, out value));
            Assert.False(SetpointGuard.TryParse("1,500", Cultures.English, out value));
        }

        [Fact]
        public void Ex1_A_point_on_a_German_screen_is_refused()
        {
            double value;
            Assert.False(SetpointGuard.TryParse("150.0", Cultures.German, out value));
            Assert.False(SetpointGuard.TryParse("1.500", Cultures.German, out value));
        }

        [Fact]
        public void Ex1_Spaces_around_the_number_are_fine_and_a_sign_is_allowed()
        {
            double value;
            Assert.True(SetpointGuard.TryParse("  -12.5 ", Cultures.English, out value));
            Assert.Equal(-12.5, value);
        }

        [Fact]
        public void Ex1_Empty_text_NaN_and_infinity_are_not_setpoints()
        {
            double value;
            Assert.False(SetpointGuard.TryParse("", Cultures.English, out value));
            Assert.False(SetpointGuard.TryParse(null, Cultures.English, out value));
            Assert.False(SetpointGuard.TryParse("NaN", Cultures.English, out value));
            Assert.False(SetpointGuard.TryParse("Infinity", Cultures.English, out value));
            Assert.False(SetpointGuard.TryParse("1e999", Cultures.English, out value));
        }

        [Fact]
        public void Ex1_A_good_entry_is_accepted_with_its_value()
        {
            var decision = Oven().Check("160", Cultures.English, 150);
            Assert.True(decision.Accepted);
            Assert.Equal(160, decision.Value);
            Assert.Equal(SetpointProblem.None, decision.Problem);
        }

        [Fact]
        public void Ex1_Out_of_range_entries_are_refused_with_the_reason()
        {
            Assert.Equal(SetpointProblem.BelowMinimum, Oven().Check("10", Cultures.English, 25).Problem);
            Assert.Equal(SetpointProblem.AboveMaximum, Oven().Check("260", Cultures.English, 245).Problem);
            Assert.False(Oven().Check("260", Cultures.English, 245).Accepted);
        }

        [Fact]
        public void Ex1_The_limits_themselves_are_allowed()
        {
            Assert.True(Oven().Check("250", Cultures.English, 240).Accepted);
            Assert.True(Oven().Check("20", Cultures.English, 30).Accepted);
        }

        [Fact]
        public void Ex1_A_jump_larger_than_the_maximum_step_is_refused()
        {
            var decision = Oven().Check("200", Cultures.English, 150);
            Assert.False(decision.Accepted);
            Assert.Equal(SetpointProblem.StepTooLarge, decision.Problem);
            Assert.True(Oven().Check("120", Cultures.English, 150).Accepted);
        }

        [Fact]
        public void Ex1_The_case_from_the_README_1500_instead_of_150_never_gets_through()
        {
            var decision = Oven().Check("150,0", Cultures.English, 140);
            Assert.Equal(SetpointProblem.NotANumber, decision.Problem);
            Assert.False(string.IsNullOrWhiteSpace(decision.Message));
        }

        [Fact]
        public void Ex1_The_message_names_the_limit()
        {
            Assert.Contains("250", Oven().Check("300", Cultures.English, 240).Message);
        }
    }

    public class Ex2_SelectBeforeOperateTests
    {
        private readonly FakeClocks _clock = new FakeClocks();
        private readonly FakeSwitchgear _gear = new FakeSwitchgear();

        private SelectBeforeOperate Make()
        {
            return new SelectBeforeOperate(_gear, _clock);
        }

        [Fact]
        public void Ex2_Select_then_operate_moves_the_device_once()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            Assert.False(string.IsNullOrEmpty(token));

            Assert.Equal(OperateResult.Done, sbo.Operate(token, "conveyor-3", "anna", "start"));
            Assert.Equal(new[] { "conveyor-3: start" }, _gear.Operations);
        }

        [Fact]
        public void Ex2_Operate_without_a_selection_does_nothing()
        {
            var sbo = Make();
            Assert.Equal(OperateResult.NotSelected, sbo.Operate("made-up", "conveyor-3", "anna", "start"));
            Assert.Empty(_gear.Operations);
        }

        [Fact]
        public void Ex2_A_token_works_only_once()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            sbo.Operate(token, "conveyor-3", "anna", "start");
            Assert.Equal(OperateResult.NotSelected, sbo.Operate(token, "conveyor-3", "anna", "start"));
            Assert.Single(_gear.Operations);
        }

        [Fact]
        public void Ex2_A_selection_expires_after_30_seconds()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            _clock.PassSeconds(31);
            Assert.Equal(OperateResult.Expired, sbo.Operate(token, "conveyor-3", "anna", "start"));
            Assert.Empty(_gear.Operations);
        }

        [Fact]
        public void Ex2_Exactly_30_seconds_is_still_in_time()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            _clock.PassSeconds(30);
            Assert.Equal(OperateResult.Done, sbo.Operate(token, "conveyor-3", "anna", "start"));
        }

        [Fact]
        public void Ex2_The_token_of_one_device_cannot_operate_another()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            Assert.Equal(OperateResult.WrongDevice, sbo.Operate(token, "conveyor-4", "anna", "start"));
            Assert.Empty(_gear.Operations);
        }

        [Fact]
        public void Ex2_Another_operator_cannot_use_the_token()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            Assert.Equal(OperateResult.WrongOperator, sbo.Operate(token, "conveyor-3", "ben", "start"));
            Assert.Empty(_gear.Operations);
        }

        [Fact]
        public void Ex2_While_one_operator_holds_a_device_another_cannot_select_it()
        {
            var sbo = Make();
            Assert.NotNull(sbo.Select("conveyor-3", "anna"));
            Assert.Null(sbo.Select("conveyor-3", "ben"));
            Assert.NotNull(sbo.Select("conveyor-4", "ben"));
        }

        [Fact]
        public void Ex2_An_expired_selection_frees_the_device_for_someone_else()
        {
            var sbo = Make();
            sbo.Select("conveyor-3", "anna");
            _clock.PassSeconds(31);
            Assert.NotNull(sbo.Select("conveyor-3", "ben"));
        }

        [Fact]
        public void Ex2_Selecting_again_replaces_the_old_token()
        {
            var sbo = Make();
            var first = sbo.Select("conveyor-3", "anna");
            var second = sbo.Select("conveyor-3", "anna");
            Assert.NotEqual(first, second);
            Assert.Equal(OperateResult.NotSelected, sbo.Operate(first, "conveyor-3", "anna", "start"));
            Assert.Equal(OperateResult.Done, sbo.Operate(second, "conveyor-3", "anna", "start"));
        }

        [Fact]
        public void Ex2_Cancel_ends_a_selection()
        {
            var sbo = Make();
            var token = sbo.Select("conveyor-3", "anna");
            sbo.Cancel(token);
            Assert.Equal(OperateResult.NotSelected, sbo.Operate(token, "conveyor-3", "anna", "start"));
            Assert.NotNull(sbo.Select("conveyor-3", "ben"));
        }
    }

    public class Ex3_CommandGateTests
    {
        private static readonly DateTimeOffset T0 = new DateTimeOffset(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);
        private readonly FakeClocks _clock = new FakeClocks(T0);

        private static Command Cmd(string id, string target, long sequence, string action, double ageSeconds = 0, double ttlSeconds = 60)
        {
            return new Command(id, target, sequence, action, T0 - TimeSpan.FromSeconds(ageSeconds), TimeSpan.FromSeconds(ttlSeconds));
        }

        [Fact]
        public void Ex3_A_fresh_new_command_is_executed()
        {
            var gate = new CommandGate(_clock);
            Assert.Equal(CommandVerdict.Execute, gate.Decide(Cmd("a", "conveyor-3", 1, "start")));
        }

        [Fact]
        public void Ex3_The_same_command_delivered_twice_runs_once()
        {
            var gate = new CommandGate(_clock);
            gate.Decide(Cmd("a", "conveyor-3", 1, "start"));
            Assert.Equal(CommandVerdict.Duplicate, gate.Decide(Cmd("a", "conveyor-3", 1, "start")));
        }

        [Fact]
        public void Ex3_A_command_from_40_minutes_ago_has_expired()
        {
            var gate = new CommandGate(_clock);
            Assert.Equal(CommandVerdict.Expired, gate.Decide(Cmd("a", "conveyor-3", 1, "start", ageSeconds: 2400)));
        }

        [Fact]
        public void Ex3_A_command_at_exactly_its_time_to_live_still_counts()
        {
            var gate = new CommandGate(_clock);
            Assert.Equal(CommandVerdict.Execute, gate.Decide(Cmd("a", "conveyor-3", 1, "start", ageSeconds: 60)));
        }

        [Fact]
        public void Ex3_An_older_command_arriving_after_a_newer_one_is_superseded()
        {
            var gate = new CommandGate(_clock);
            Assert.Equal(CommandVerdict.Execute, gate.Decide(Cmd("b", "conveyor-3", 2, "stop")));
            Assert.Equal(CommandVerdict.Superseded, gate.Decide(Cmd("a", "conveyor-3", 1, "start")));
        }

        [Fact]
        public void Ex3_Sequences_are_per_target()
        {
            var gate = new CommandGate(_clock);
            gate.Decide(Cmd("a", "conveyor-3", 7, "stop"));
            Assert.Equal(CommandVerdict.Execute, gate.Decide(Cmd("b", "conveyor-4", 1, "start")));
        }

        [Fact]
        public void Ex3_An_expired_command_does_not_block_the_next_one()
        {
            var gate = new CommandGate(_clock);
            Assert.Equal(CommandVerdict.Expired, gate.Decide(Cmd("a", "conveyor-3", 5, "start", ageSeconds: 600)));
            Assert.Equal(CommandVerdict.Execute, gate.Decide(Cmd("b", "conveyor-3", 3, "stop")));
        }

        [Fact]
        public void Ex3_An_expired_command_redelivered_is_a_duplicate()
        {
            var gate = new CommandGate(_clock);
            gate.Decide(Cmd("a", "conveyor-3", 1, "start", ageSeconds: 600));
            Assert.Equal(CommandVerdict.Duplicate, gate.Decide(Cmd("a", "conveyor-3", 1, "start", ageSeconds: 600)));
        }

        [Fact]
        public void Ex3_Time_passing_makes_a_waiting_command_expire()
        {
            var gate = new CommandGate(_clock);
            var command = Cmd("a", "conveyor-3", 1, "start");
            _clock.PassSeconds(61);
            Assert.Equal(CommandVerdict.Expired, gate.Decide(command));
        }
    }

    public class Ex4_VerifiedWriterTests
    {
        private const string Tag = "Press1.Setpoint";

        [Fact]
        public async Task Ex4_A_write_that_sticks_is_verified_on_the_first_attempt()
        {
            var device = new FakeTagDevice();
            var result = await Wait.Soon(new VerifiedWriter(device, 3, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Verified, result.Outcome);
            Assert.Equal(1, result.Attempts);
            Assert.Equal(80, result.ReadBack);
            Assert.Equal(1, device.Writes);
            Assert.Equal(1, device.Reads);
        }

        [Fact]
        public async Task Ex4_A_lost_write_is_noticed_and_written_again()
        {
            var device = new FakeTagDevice { LoseNextWrites = 1 };
            device.Set(Tag, 70);
            var result = await Wait.Soon(new VerifiedWriter(device, 3, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Verified, result.Outcome);
            Assert.Equal(2, result.Attempts);
            Assert.Equal(80, device.Peek(Tag));
        }

        [Fact]
        public async Task Ex4_A_clamped_value_is_a_mismatch_with_what_the_PLC_really_holds()
        {
            var device = new FakeTagDevice();
            device.ClampAt(Tag, 75);
            var result = await Wait.Soon(new VerifiedWriter(device, 2, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Mismatch, result.Outcome);
            Assert.Equal(75, result.ReadBack);
            Assert.Equal(2, result.Attempts);
            Assert.Null(result.Error);
        }

        [Fact]
        public async Task Ex4_A_panel_in_local_mode_ignores_the_write_and_that_is_reported()
        {
            var device = new FakeTagDevice { LocalMode = true };
            device.Set(Tag, 70);
            var result = await Wait.Soon(new VerifiedWriter(device, 2, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Mismatch, result.Outcome);
            Assert.Equal(70, result.ReadBack);
        }

        [Fact]
        public async Task Ex4_A_failing_write_is_tried_again()
        {
            var device = new FakeTagDevice { FailNextWrites = 1 };
            var result = await Wait.Soon(new VerifiedWriter(device, 3, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Verified, result.Outcome);
            Assert.Equal(2, result.Attempts);
        }

        [Fact]
        public async Task Ex4_A_device_that_keeps_failing_gives_Failed_with_the_error()
        {
            var device = new FakeTagDevice { FailNextWrites = 10 };
            var result = await Wait.Soon(new VerifiedWriter(device, 3, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Failed, result.Outcome);
            Assert.Equal(3, result.Attempts);
            Assert.Equal(3, device.Writes);
            Assert.Contains("timed out", result.Error);
            Assert.True(double.IsNaN(result.ReadBack));
        }

        [Fact]
        public async Task Ex4_A_failed_read_back_counts_as_a_failed_attempt()
        {
            var device = new FakeTagDevice { FailNextReads = 1 };
            var result = await Wait.Soon(new VerifiedWriter(device, 3, 0.01).WriteAsync(Tag, 80, CancellationToken.None));

            Assert.Equal(WriteOutcome.Verified, result.Outcome);
            Assert.Equal(2, result.Attempts);
        }

        [Fact]
        public async Task Ex4_A_small_difference_within_the_tolerance_is_verified()
        {
            var device = new FakeTagDevice();
            device.ClampAt(Tag, 79.995);
            var result = await Wait.Soon(new VerifiedWriter(device, 1, 0.01).WriteAsync(Tag, 80, CancellationToken.None));
            Assert.Equal(WriteOutcome.Verified, result.Outcome);
        }

        [Fact]
        public async Task Ex4_Cancelling_is_not_reported_as_a_device_failure()
        {
            var device = new FakeTagDevice();
            var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            var task = new VerifiedWriter(device, 3, 0.01).WriteAsync(Tag, 80, cancelled.Token);
            await Task.WhenAny(task, Task.Delay(5000));
            Assert.True(task.IsCompleted, "WriteAsync did not finish within 5 seconds.");
            Assert.True(task.IsCanceled || task.Exception.InnerException is OperationCanceledException, "Expected cancellation, got " + (task.Exception == null ? "a result" : task.Exception.InnerException.GetType().Name));
        }
    }

    public class Ex5_HeartbeatWatchdogTests
    {
        private readonly FakeClocks _clock = new FakeClocks();
        private readonly List<string> _events = new List<string>();

        private HeartbeatWatchdog Make(int beatsToRecover = 3)
        {
            return new HeartbeatWatchdog(_clock, TimeSpan.FromSeconds(3), beatsToRecover, () => _events.Add("lost"), () => _events.Add("restored"));
        }

        [Fact]
        public void Ex5_It_starts_as_Starting_and_the_first_beat_makes_it_Healthy()
        {
            var dog = Make();
            Assert.Equal(LinkState.Starting, dog.State);
            dog.Beat(1);
            Assert.Equal(LinkState.Healthy, dog.State);
            Assert.Empty(_events);
        }

        [Fact]
        public void Ex5_Regular_beats_keep_it_Healthy()
        {
            var dog = Make();
            for (var i = 1; i <= 10; i++)
            {
                dog.Beat(i);
                _clock.PassSeconds(1);
                dog.Check();
            }

            Assert.Equal(LinkState.Healthy, dog.State);
            Assert.Empty(_events);
        }

        [Fact]
        public void Ex5_Silence_longer_than_the_timeout_is_Lost_and_onLost_runs_once()
        {
            var dog = Make();
            dog.Beat(1);
            _clock.PassSeconds(3.5);
            dog.Check();
            dog.Check();
            _clock.PassSeconds(5);
            dog.Check();

            Assert.Equal(LinkState.Lost, dog.State);
            Assert.Equal(new[] { "lost" }, _events);
        }

        [Fact]
        public void Ex5_Exactly_the_timeout_is_not_yet_lost()
        {
            var dog = Make();
            dog.Beat(1);
            _clock.PassSeconds(3);
            dog.Check();
            Assert.Equal(LinkState.Healthy, dog.State);
        }

        [Fact]
        public void Ex5_A_counter_that_stops_changing_is_a_frozen_peer_even_if_messages_arrive()
        {
            var dog = Make();
            dog.Beat(41);
            for (var i = 0; i < 5; i++)
            {
                _clock.PassSeconds(1);
                dog.Beat(41);
                dog.Check();
            }

            Assert.Equal(LinkState.Lost, dog.State);
        }

        [Fact]
        public void Ex5_A_peer_that_never_answers_is_Lost_too()
        {
            var dog = Make();
            _clock.PassSeconds(4);
            dog.Check();
            Assert.Equal(LinkState.Lost, dog.State);
            Assert.Equal(new[] { "lost" }, _events);
        }

        [Fact]
        public void Ex5_One_beat_after_a_loss_is_not_enough_to_recover()
        {
            var dog = Make();
            dog.Beat(1);
            _clock.PassSeconds(4);
            dog.Check();
            dog.Beat(2);
            dog.Beat(3);
            Assert.Equal(LinkState.Lost, dog.State);
            dog.Beat(4);
            Assert.Equal(LinkState.Healthy, dog.State);
            Assert.Equal(new[] { "lost", "restored" }, _events);
        }

        [Fact]
        public void Ex5_A_gap_during_recovery_starts_the_count_again()
        {
            var dog = Make();
            dog.Beat(1);
            _clock.PassSeconds(4);
            dog.Check();
            dog.Beat(2);
            dog.Beat(3);
            _clock.PassSeconds(4);
            dog.Check();
            dog.Beat(4);
            Assert.Equal(LinkState.Lost, dog.State);
            dog.Beat(5);
            dog.Beat(6);
            Assert.Equal(LinkState.Healthy, dog.State);
        }

        [Fact]
        public void Ex5_It_can_be_lost_and_restored_again()
        {
            var dog = Make(beatsToRecover: 1);
            dog.Beat(1);
            _clock.PassSeconds(4);
            dog.Check();
            dog.Beat(2);
            _clock.PassSeconds(4);
            dog.Check();
            dog.Beat(3);
            Assert.Equal(new[] { "lost", "restored", "lost", "restored" }, _events);
        }
    }

    public class Ex6_AuditTrailTests
    {
        private readonly FakeClocks _clock = new FakeClocks();
        private readonly InMemoryAuditStore _store = new InMemoryAuditStore();

        private AuditTrail Make()
        {
            return new AuditTrail(_store, _clock);
        }

        private AuditTrail WithThree()
        {
            var trail = Make();
            trail.Append("anna", "Oven.Setpoint", "150", "160", "recipe B");
            _clock.PassSeconds(60);
            trail.Append("ben", "Oven.Setpoint", "160", "155", "overshoot");
            _clock.PassSeconds(60);
            trail.Append("anna", "Line.Speed", "120", "110", "jam at station 4");
            return trail;
        }

        [Fact]
        public void Ex6_An_entry_records_who_what_when_and_why()
        {
            var entry = Make().Append("anna", "Oven.Setpoint", "150", "160", "recipe B");

            Assert.Equal(1, entry.Number);
            Assert.Equal(_clock.UtcNow, entry.AtUtc);
            Assert.Equal("anna", entry.User);
            Assert.Equal("Oven.Setpoint", entry.Tag);
            Assert.Equal("150", entry.OldValue);
            Assert.Equal("160", entry.NewValue);
            Assert.Equal("recipe B", entry.Reason);
            Assert.Single(_store.All());
        }

        [Fact]
        public void Ex6_The_first_entry_has_an_empty_previous_hash_and_a_correct_hash()
        {
            var entry = Make().Append("anna", "Oven.Setpoint", "150", "160", "recipe B");
            Assert.Equal("", entry.PreviousHash);
            Assert.Equal(AuditTrail.HashOf(1, entry.AtUtc, "anna", "Oven.Setpoint", "150", "160", "recipe B", ""), entry.Hash);
        }

        [Fact]
        public void Ex6_Each_entry_points_to_the_one_before()
        {
            WithThree();
            var all = _store.All();
            Assert.Equal(new long[] { 1, 2, 3 }, all.Select(e => e.Number));
            Assert.Equal(all[0].Hash, all[1].PreviousHash);
            Assert.Equal(all[1].Hash, all[2].PreviousHash);
        }

        [Fact]
        public void Ex6_A_change_without_a_user_or_a_reason_is_refused()
        {
            var trail = Make();
            Assert.Throws<ArgumentException>(() => trail.Append("", "Oven.Setpoint", "150", "160", "recipe B"));
            Assert.Throws<ArgumentException>(() => trail.Append("anna", "Oven.Setpoint", "150", "160", "  "));
            Assert.Throws<ArgumentException>(() => trail.Append(null, "Oven.Setpoint", "150", "160", "recipe B"));
            Assert.Empty(_store.All());
        }

        [Fact]
        public void Ex6_An_untouched_trail_verifies()
        {
            Assert.Equal(-1, WithThree().Verify());
            Assert.Equal(-1, Make().Verify());
        }

        [Fact]
        public void Ex6_An_edited_entry_is_found()
        {
            var trail = WithThree();
            _store.Tamper(1, "150");
            Assert.Equal(1, trail.Verify());
        }

        [Fact]
        public void Ex6_A_deleted_entry_is_found()
        {
            var trail = WithThree();
            _store.RemoveAt(1);
            Assert.Equal(1, trail.Verify());
        }

        [Fact]
        public void Ex6_Editing_the_last_entry_is_found_too()
        {
            var trail = WithThree();
            _store.Tamper(2, "200");
            Assert.Equal(2, trail.Verify());
        }

        [Fact]
        public async Task Ex6_Changes_from_many_threads_get_unique_numbers_and_a_valid_chain()
        {
            var trail = Make();
            var start = new ManualResetEventSlim();
            var writers = Enumerable.Range(0, 8).Select(t => Task.Run(() =>
            {
                start.Wait(TimeSpan.FromSeconds(5));
                for (var i = 0; i < 25; i++) trail.Append("user" + t, "Tag" + i, "0", "1", "load test");
            })).ToArray();
            start.Set();
            await Wait.Soon(Task.WhenAll(writers).ContinueWith(_ => 0));

            var all = _store.All();
            Assert.Equal(200, all.Count);
            Assert.Equal(Enumerable.Range(1, 200).Select(i => (long)i), all.Select(e => e.Number));
            Assert.Equal(-1, trail.Verify());
        }
    }
}
