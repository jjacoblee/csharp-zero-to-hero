using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M25.Messaging.Support;
using Xunit;
#if USE_SOLUTIONS
using M25.Messaging.Solutions;
#else
using M25.Messaging.Exercises;
#endif

namespace M25.Messaging.Tests
{
    public class Ex1_OutboxWriteTests
    {
        private readonly FakeDatabase _db = new FakeDatabase();

        [Fact]
        public void Ex1_The_order_and_its_message_are_stored_together()
        {
            new OrderService(_db).PlaceOrder(new Order("PO-1001", "valve", 5));

            Assert.Equal("PO-1001", Assert.Single(_db.Orders).OrderNo);
            var row = Assert.Single(_db.Outbox);
            Assert.Equal("order-placed:PO-1001", row.Message.Id);
            Assert.Equal("order.placed", row.Message.Type);
            Assert.Equal("PO-1001", row.Message.Body);
            Assert.False(row.Sent);
        }

        [Fact]
        public void Ex1_It_is_one_transaction_not_two()
        {
            new OrderService(_db).PlaceOrder(new Order("PO-1001", "valve", 5));

            Assert.Equal(1, _db.CommitCount);
        }

        [Fact]
        public void Ex1_When_the_commit_fails_neither_is_stored()
        {
            _db.FailNextCommit = true;

            Assert.Throws<InvalidOperationException>(() => new OrderService(_db).PlaceOrder(new Order("PO-1001", "valve", 5)));

            Assert.Empty(_db.Orders);
            Assert.Empty(_db.Outbox);
        }

        [Fact]
        public void Ex1_After_a_failed_commit_the_same_order_can_be_placed_again()
        {
            var service = new OrderService(_db);
            _db.FailNextCommit = true;
            Assert.Throws<InvalidOperationException>(() => service.PlaceOrder(new Order("PO-1001", "valve", 5)));

            service.PlaceOrder(new Order("PO-1001", "valve", 5));

            Assert.Single(_db.Orders);
            Assert.Single(_db.Outbox);
        }

        [Fact]
        public void Ex1_The_message_id_is_derived_from_the_order_so_it_is_the_same_every_time()
        {
            var service = new OrderService(_db);

            service.PlaceOrder(new Order("PO-1001", "valve", 5));
            service.PlaceOrder(new Order("PO-1002", "seal", 20));

            Assert.Equal(new[] { "order-placed:PO-1001", "order-placed:PO-1002" }, _db.Outbox.Select(row => row.Message.Id));
            Assert.Equal(new long[] { 1, 2 }, _db.Outbox.Select(row => row.Sequence));
        }

        [Fact]
        public void Ex1_Null_is_refused_and_nothing_is_stored()
        {
            Assert.Throws<ArgumentNullException>(() => new OrderService(_db).PlaceOrder(null));

            Assert.Empty(_db.Outbox);
            Assert.Equal(0, _db.CommitCount);
        }
    }

    public class Ex2_OutboxRelayTests
    {
        private readonly FakeDatabase _db = new FakeDatabase();
        private readonly FakeBroker _broker = new FakeBroker();

        private void Fill(int count)
        {
            for (var i = 1; i <= count; i++)
            {
                using (var tx = _db.Begin())
                {
                    tx.AddToOutbox(new Message("m" + i, "order.placed", "PO-" + i));
                    tx.Commit();
                }
            }
        }

        private OutboxRelay Relay()
        {
            return new OutboxRelay(_db, _broker);
        }

        [Fact]
        public void Ex2_Sends_the_waiting_messages_oldest_first_and_marks_them()
        {
            Fill(3);

            var sent = Relay().DispatchPending(10);

            Assert.Equal(3, sent);
            Assert.Equal(new[] { "m1", "m2", "m3" }, _broker.Published.Select(m => m.Id));
            Assert.All(_db.Outbox, row => Assert.True(row.Sent));
        }

        [Fact]
        public void Ex2_Nothing_waiting_means_nothing_to_do()
        {
            Assert.Equal(0, Relay().DispatchPending(10));
            Assert.Empty(_broker.Published);
        }

        [Fact]
        public void Ex2_A_second_run_does_not_send_them_again()
        {
            Fill(3);
            var relay = Relay();
            relay.DispatchPending(10);

            Assert.Equal(0, relay.DispatchPending(10));
            Assert.Equal(3, _broker.Published.Count);
        }

        [Fact]
        public void Ex2_It_takes_at_most_one_batch_per_run()
        {
            Fill(5);
            var relay = Relay();

            Assert.Equal(2, relay.DispatchPending(2));
            Assert.Equal(new[] { "m1", "m2" }, _broker.Published.Select(m => m.Id));

            Assert.Equal(2, relay.DispatchPending(2));
            Assert.Equal(1, relay.DispatchPending(2));
            Assert.Equal(new[] { "m1", "m2", "m3", "m4", "m5" }, _broker.Published.Select(m => m.Id));
        }

        [Fact]
        public void Ex2_When_the_broker_goes_down_it_stops_and_keeps_the_rest_for_later()
        {
            Fill(4);
            _broker.IsDown = message => message.Id == "m3";

            var sent = Relay().DispatchPending(10);

            Assert.Equal(2, sent);
            Assert.Equal(new[] { "m1", "m2" }, _broker.Published.Select(m => m.Id));
            Assert.Equal(new[] { true, true, false, false }, _db.Outbox.Select(row => row.Sent));
        }

        [Fact]
        public void Ex2_After_the_broker_is_back_the_order_is_still_right()
        {
            Fill(4);
            var relay = Relay();
            _broker.IsDown = message => message.Id == "m3";
            relay.DispatchPending(10);

            _broker.IsDown = _ => false;
            Assert.Equal(2, relay.DispatchPending(10));

            Assert.Equal(new[] { "m1", "m2", "m3", "m4" }, _broker.Published.Select(m => m.Id));
        }

        [Fact]
        public void Ex2_Each_row_is_marked_right_after_its_own_publish()
        {
            // If all rows were marked in one transaction at the end, a crash half way would
            // resend everything. One small transaction per row limits the damage to one message.
            Fill(3);

            Relay().DispatchPending(10);

            Assert.Equal(3 + 3, _db.CommitCount);              // 3 from Fill, then one per sent row
        }

        [Fact]
        public void Ex2_A_crash_between_publish_and_mark_means_the_message_goes_out_twice()
        {
            // This is not a bug to fix. It is the guarantee: "at least once". The message keeps
            // its id, so an idempotent receiver (exercise 3) recognises the duplicate.
            Fill(2);
            var relay = Relay();
            _db.FailNextCommit = true;

            Assert.Throws<InvalidOperationException>(() => relay.DispatchPending(10));
            Assert.Equal(new[] { "m1" }, _broker.Published.Select(m => m.Id));
            Assert.False(_db.Outbox[0].Sent);

            relay.DispatchPending(10);

            Assert.Equal(new[] { "m1", "m1", "m2" }, _broker.Published.Select(m => m.Id));
            Assert.All(_db.Outbox, row => Assert.True(row.Sent));
        }
    }

    public class Ex3_InboxTests
    {
        private readonly FakeDatabase _db = new FakeDatabase();

        private static Message Consumed(string id)
        {
            return new Message(id, "material.consumed", "valve;5");
        }

        [Fact]
        public void Ex3_A_new_message_is_applied_and_remembered()
        {
            var handled = new InboxConsumer(_db).Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5));

            Assert.True(handled);
            Assert.Equal(-5, _db.StockOf("valve"));
            Assert.Contains("m1", _db.Inbox);
        }

        [Fact]
        public void Ex3_The_same_message_again_changes_nothing()
        {
            var consumer = new InboxConsumer(_db);
            consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5));

            var again = consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5));
            consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5));

            Assert.False(again);
            Assert.Equal(-5, _db.StockOf("valve"));
        }

        [Fact]
        public void Ex3_For_a_duplicate_the_effect_is_not_even_called()
        {
            var consumer = new InboxConsumer(_db);
            consumer.Handle(Consumed("m1"), tx => { });
            var called = false;

            consumer.Handle(Consumed("m1"), tx => called = true);

            Assert.False(called);
        }

        [Fact]
        public void Ex3_Different_messages_are_all_applied()
        {
            var consumer = new InboxConsumer(_db);

            consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5));
            consumer.Handle(Consumed("m2"), tx => tx.ChangeStock("valve", -5));

            Assert.Equal(-10, _db.StockOf("valve"));
        }

        [Fact]
        public void Ex3_The_inbox_entry_and_the_effect_are_one_transaction()
        {
            new InboxConsumer(_db).Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5));

            Assert.Equal(1, _db.CommitCount);
        }

        [Fact]
        public void Ex3_When_the_effect_fails_the_message_is_not_marked_as_processed()
        {
            var consumer = new InboxConsumer(_db);

            Assert.Throws<InvalidOperationException>(() => consumer.Handle(Consumed("m1"), tx =>
            {
                tx.ChangeStock("valve", -5);
                throw new InvalidOperationException("the bin does not exist");
            }));

            Assert.Equal(0, _db.StockOf("valve"));
            Assert.DoesNotContain("m1", _db.Inbox);

            // So the redelivery gets a real second chance:
            Assert.True(consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5)));
            Assert.Equal(-5, _db.StockOf("valve"));
        }

        [Fact]
        public void Ex3_When_the_commit_fails_nothing_is_stored_and_a_retry_works()
        {
            var consumer = new InboxConsumer(_db);
            _db.FailNextCommit = true;

            Assert.Throws<InvalidOperationException>(() => consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5)));
            Assert.Equal(0, _db.StockOf("valve"));

            Assert.True(consumer.Handle(Consumed("m1"), tx => tx.ChangeStock("valve", -5)));
            Assert.Equal(-5, _db.StockOf("valve"));
        }

        [Fact]
        public void Ex3_Outbox_relay_and_inbox_together_give_exactly_one_effect()
        {
            // The whole chain: a crash in the relay sends the message twice (exercise 2),
            // the inbox on the other side applies it once.
            var senderDb = new FakeDatabase();
            var broker = new FakeBroker();
            using (var tx = senderDb.Begin())
            {
                tx.AddToOutbox(Consumed("m1"));
                tx.Commit();
            }

            var relay = new OutboxRelay(senderDb, broker);
            senderDb.FailNextCommit = true;
            Assert.Throws<InvalidOperationException>(() => relay.DispatchPending(10));
            relay.DispatchPending(10);
            Assert.Equal(2, broker.Published.Count);

            var consumer = new InboxConsumer(_db);
            foreach (var message in broker.Published) consumer.Handle(message, tx => tx.ChangeStock("valve", -5));

            Assert.Equal(-5, _db.StockOf("valve"));
        }
    }

    public class Ex4_MessagePumpTests
    {
        private readonly FakeQueue _queue = new FakeQueue();

        private static Message M(string id)
        {
            return new Message(id, "label.print", id);
        }

        [Fact]
        public void Ex4_An_empty_queue_is_reported_and_the_handler_is_not_called()
        {
            var called = false;

            Assert.False(new MessagePump(_queue, 3, m => called = true).ProcessOne());
            Assert.False(called);
        }

        [Fact]
        public void Ex4_A_handled_message_is_completed()
        {
            _queue.Send(M("m1"));
            var handled = new List<string>();

            Assert.True(new MessagePump(_queue, 3, m => handled.Add(m.Id)).ProcessOne());

            Assert.Equal(new[] { "m1" }, handled);
            Assert.Equal("m1", Assert.Single(_queue.Completed).Id);
            Assert.Equal(0, _queue.Count);
            Assert.Empty(_queue.DeadLetters);
        }

        [Fact]
        public void Ex4_A_failing_message_goes_back_and_is_delivered_again()
        {
            _queue.Send(M("m1"));
            var attempts = 0;
            var pump = new MessagePump(_queue, 3, m =>
            {
                if (++attempts == 1) throw new TimeoutException("printer did not answer");
            });

            Assert.True(pump.ProcessOne());
            Assert.Equal(1, _queue.Count);                       // abandoned: back in the queue
            Assert.Empty(_queue.Completed);

            Assert.True(pump.ProcessOne());
            Assert.Equal(2, attempts);
            Assert.Single(_queue.Completed);
            Assert.Equal(0, _queue.Count);
        }

        [Fact]
        public void Ex4_A_message_that_keeps_failing_is_dead_lettered_after_the_last_allowed_delivery()
        {
            _queue.Send(M("m1"));
            var attempts = 0;
            var pump = new MessagePump(_queue, 3, m => { attempts++; throw new TimeoutException("printer did not answer"); });

            while (pump.ProcessOne()) { }

            Assert.Equal(3, attempts);
            var dead = Assert.Single(_queue.DeadLetters);
            Assert.Equal("m1", dead.Message.Id);
            Assert.Equal("gave up after 3 deliveries: printer did not answer", dead.Reason);
            Assert.Empty(_queue.Completed);
            Assert.Equal(0, _queue.Count);
        }

        [Fact]
        public void Ex4_An_invalid_message_is_dead_lettered_at_once()
        {
            _queue.Send(M("m1"));
            var attempts = 0;
            var pump = new MessagePump(_queue, 3, m => { attempts++; throw new InvalidMessageException("unknown label format 'X9'"); });

            while (pump.ProcessOne()) { }

            Assert.Equal(1, attempts);
            Assert.Equal("unknown label format 'X9'", Assert.Single(_queue.DeadLetters).Reason);
        }

        [Fact]
        public void Ex4_One_poison_message_does_not_block_the_others()
        {
            _queue.Send(M("m1"));
            _queue.Send(M("bad"));
            _queue.Send(M("m3"));
            var pump = new MessagePump(_queue, 3, m =>
            {
                if (m.Id == "bad") throw new InvalidOperationException("boom");
            });

            while (pump.ProcessOne()) { }

            Assert.Equal(new[] { "m1", "m3" }, _queue.Completed.Select(m => m.Id));
            Assert.Equal("bad", Assert.Single(_queue.DeadLetters).Message.Id);
        }

        [Fact]
        public void Ex4_Every_message_is_settled_exactly_once()
        {
            for (var i = 0; i < 10; i++) _queue.Send(M("m" + i));
            var pump = new MessagePump(_queue, 2, m =>
            {
                if (m.Id == "m3" || m.Id == "m7") throw new TimeoutException();
            });

            while (pump.ProcessOne()) { }

            Assert.Equal(8, _queue.Completed.Count);
            Assert.Equal(2, _queue.DeadLetters.Count);
            Assert.Equal(10, _queue.Completed.Select(m => m.Id).Concat(_queue.DeadLetters.Select(d => d.Message.Id)).Distinct().Count());
        }
    }

    public class Ex5_SagaTests
    {
        private sealed class Step : ISagaStep
        {
            private readonly List<string> _log;
            private readonly bool _fails;
            private readonly bool _compensationFails;

            public Step(string name, List<string> log, bool fails = false, bool compensationFails = false)
            {
                Name = name;
                _log = log;
                _fails = fails;
                _compensationFails = compensationFails;
            }

            public string Name { get; }

            public async Task ExecuteAsync()
            {
                await Task.Yield();
                if (_fails) throw new InvalidOperationException(Name + " failed");
                _log.Add("do " + Name);
            }

            public async Task CompensateAsync()
            {
                await Task.Yield();
                if (_compensationFails) throw new InvalidOperationException("cannot undo " + Name);
                _log.Add("undo " + Name);
            }
        }

        private readonly List<string> _log = new List<string>();

        [Fact]
        public async Task Ex5_When_every_step_works_nothing_is_undone()
        {
            var result = await Saga.RunAsync(new ISagaStep[]
            {
                new Step("reserve material", _log), new Step("book machine", _log), new Step("confirm to ERP", _log),
            });

            Assert.True(result.Succeeded);
            Assert.Null(result.FailedStep);
            Assert.Null(result.Error);
            Assert.Empty(result.Compensated);
            Assert.Empty(result.CompensationFailures);
            Assert.Equal(new[] { "do reserve material", "do book machine", "do confirm to ERP" }, _log);
        }

        [Fact]
        public async Task Ex5_When_a_step_fails_the_completed_ones_are_undone_newest_first()
        {
            var result = await Saga.RunAsync(new ISagaStep[]
            {
                new Step("reserve material", _log), new Step("book machine", _log), new Step("confirm to ERP", _log, fails: true),
            });

            Assert.False(result.Succeeded);
            Assert.Equal("confirm to ERP", result.FailedStep);
            Assert.Equal("confirm to ERP failed", result.Error.Message);
            Assert.Equal(new[] { "book machine", "reserve material" }, result.Compensated);
            Assert.Equal(new[] { "do reserve material", "do book machine", "undo book machine", "undo reserve material" }, _log);
        }

        [Fact]
        public async Task Ex5_Steps_after_the_failed_one_never_run()
        {
            await Saga.RunAsync(new ISagaStep[]
            {
                new Step("reserve material", _log), new Step("book machine", _log, fails: true), new Step("confirm to ERP", _log),
            });

            Assert.DoesNotContain("do confirm to ERP", _log);
            Assert.DoesNotContain("undo confirm to ERP", _log);
        }

        [Fact]
        public async Task Ex5_The_failed_step_itself_is_not_compensated()
        {
            var result = await Saga.RunAsync(new ISagaStep[]
            {
                new Step("reserve material", _log), new Step("book machine", _log, fails: true),
            });

            Assert.Equal(new[] { "reserve material" }, result.Compensated);
            Assert.DoesNotContain("undo book machine", _log);
        }

        [Fact]
        public async Task Ex5_A_failure_in_the_first_step_leaves_nothing_to_undo()
        {
            var result = await Saga.RunAsync(new ISagaStep[] { new Step("reserve material", _log, fails: true), new Step("book machine", _log) });

            Assert.False(result.Succeeded);
            Assert.Empty(result.Compensated);
            Assert.Empty(_log);
        }

        [Fact]
        public async Task Ex5_A_compensation_that_fails_is_reported_and_the_rest_is_still_undone()
        {
            var result = await Saga.RunAsync(new ISagaStep[]
            {
                new Step("reserve material", _log),
                new Step("book machine", _log, compensationFails: true),
                new Step("print labels", _log),
                new Step("confirm to ERP", _log, fails: true),
            });

            Assert.False(result.Succeeded);
            Assert.Equal("confirm to ERP", result.FailedStep);
            Assert.Equal(new[] { "print labels", "reserve material" }, result.Compensated);
            Assert.Equal(new[] { "book machine" }, result.CompensationFailures);
        }

        [Fact]
        public async Task Ex5_No_steps_is_a_success()
        {
            Assert.True((await Saga.RunAsync(new ISagaStep[0])).Succeeded);
        }
    }

    public class Ex6_ReconcilerTests
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 3, 2, 2, 0, 0, TimeSpan.Zero);
        private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);

        private static OrderSnapshot S(string orderNo, long version, int minutesAgo = 120)
        {
            return new OrderSnapshot(orderNo, version, Now.AddMinutes(-minutesAgo));
        }

        private static string[] Plan(OrderSnapshot[] erp, OrderSnapshot[] mes)
        {
            return Reconciler.Plan(erp, mes, Now, Grace).Select(fix => fix.ToString()).ToArray();
        }

        [Fact]
        public void Ex6_Two_systems_that_agree_need_no_fix()
        {
            Assert.Empty(Plan(new[] { S("PO-1", 3), S("PO-2", 1) }, new[] { S("PO-2", 1), S("PO-1", 3) }));
        }

        [Fact]
        public void Ex6_An_order_the_MES_never_received_is_created()
        {
            Assert.Equal(new[] { "CreateInMes PO-2" }, Plan(new[] { S("PO-1", 1), S("PO-2", 1) }, new[] { S("PO-1", 1) }));
        }

        [Fact]
        public void Ex6_An_order_the_MES_has_in_an_old_version_is_updated()
        {
            Assert.Equal(new[] { "UpdateMes PO-1" }, Plan(new[] { S("PO-1", 4) }, new[] { S("PO-1", 2) }));
        }

        [Fact]
        public void Ex6_A_copy_that_is_ahead_of_its_owner_needs_a_human()
        {
            Assert.Equal(new[] { "Investigate PO-1" }, Plan(new[] { S("PO-1", 2) }, new[] { S("PO-1", 5) }));
        }

        [Fact]
        public void Ex6_An_order_only_the_MES_knows_needs_a_human()
        {
            Assert.Equal(new[] { "Investigate PO-9" }, Plan(new[] { S("PO-1", 1) }, new[] { S("PO-1", 1), S("PO-9", 1) }));
        }

        [Fact]
        public void Ex6_A_change_that_is_only_minutes_old_is_left_alone_its_message_is_still_travelling()
        {
            var erp = new[] { S("PO-1", 2, minutesAgo: 3), S("PO-2", 1, minutesAgo: 1), S("PO-3", 2, minutesAgo: 11) };
            var mes = new[] { S("PO-1", 1), S("PO-3", 1) };

            Assert.Equal(new[] { "UpdateMes PO-3" }, Plan(erp, mes));
        }

        [Fact]
        public void Ex6_Exactly_at_the_grace_limit_it_is_no_longer_protected()
        {
            Assert.Equal(new[] { "CreateInMes PO-1" }, Plan(new[] { S("PO-1", 1, minutesAgo: 10) }, new OrderSnapshot[0]));
        }

        [Fact]
        public void Ex6_The_plan_is_sorted_by_order_number()
        {
            var erp = new[] { S("PO-30", 1), S("PO-10", 2), S("PO-20", 1) };
            var mes = new[] { S("PO-10", 1), S("PO-05", 1), S("PO-20", 4) };

            Assert.Equal(new[] { "Investigate PO-05", "UpdateMes PO-10", "Investigate PO-20", "CreateInMes PO-30" }, Plan(erp, mes));
        }

        [Fact]
        public void Ex6_Empty_systems_are_in_sync()
        {
            Assert.Empty(Plan(new OrderSnapshot[0], new OrderSnapshot[0]));
        }
    }
}
