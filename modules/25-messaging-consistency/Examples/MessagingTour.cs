using System;
using System.Collections.Generic;
using System.Linq;
using M25.Messaging.Support;
using Xunit;

// Run with:  make examples M=25     (Windows: .\course examples 25)

namespace M25.Messaging.Examples
{
    public class MessagingTour
    {
        private readonly ITestOutputHelper _output;

        public MessagingTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void The_dual_write_problem_save_then_publish()
        {
            // The obvious code: save to the database, then tell the broker. Two systems, two writes.
            var db = new FakeDatabase();
            var broker = new FakeBroker { IsDown = _ => true };       // the broker is down for a minute

            using (var tx = db.Begin())
            {
                tx.AddOrder(new Order("PO-1", "valve", 5));
                tx.Commit();                                          // write 1: worked
            }

            Assert.Throws<BrokerUnavailableException>(() => broker.Publish(new Message("m1", "order.placed", "PO-1")));   // write 2: failed

            // The order exists, and nobody will ever be told. The MES never schedules it.
            Assert.Single(db.Orders);
            Assert.Empty(broker.Published);
        }

        [Fact]
        public void The_dual_write_problem_publish_then_save()
        {
            // Turning the order around only changes which way it breaks.
            var db = new FakeDatabase { FailNextCommit = true };
            var broker = new FakeBroker();

            broker.Publish(new Message("m1", "order.placed", "PO-1"));   // write 1: worked

            Assert.Throws<InvalidOperationException>(() =>
            {
                using (var tx = db.Begin())
                {
                    tx.AddOrder(new Order("PO-1", "valve", 5));
                    tx.Commit();                                         // write 2: failed
                }
            });

            // Now the MES schedules an order that does not exist.
            Assert.Empty(db.Orders);
            Assert.Single(broker.Published);

            // There is no ordering of two separate writes that is safe. The outbox (exercise 1)
            // makes it ONE write, and moves the second system behind a retry loop (exercise 2).
        }

        [Fact]
        public void A_transaction_is_all_or_nothing()
        {
            var db = new FakeDatabase();

            using (var tx = db.Begin())
            {
                tx.AddOrder(new Order("PO-1", "valve", 5));
                tx.ChangeStock("valve", -5);
                // no Commit: leaving the using block rolls everything back
            }

            Assert.Empty(db.Orders);
            Assert.Equal(0, db.StockOf("valve"));
        }

        [Fact]
        public void A_queue_gives_each_message_to_one_consumer_a_topic_gives_it_to_every_subscriber()
        {
            var messages = new[] { "m1", "m2", "m3", "m4" };

            // QUEUE with two competing consumers (two instances of the same service): the work is shared.
            var queue = new Queue<string>(messages);
            var workerA = new List<string>();
            var workerB = new List<string>();
            while (queue.Count > 0)
            {
                workerA.Add(queue.Dequeue());
                if (queue.Count > 0) workerB.Add(queue.Dequeue());
            }

            Assert.Equal(4, workerA.Count + workerB.Count);            // each message handled once, by one of them

            // TOPIC with two subscriptions (two DIFFERENT services): each gets its own copy of everything.
            var labelService = new List<string>(messages);
            var qualityService = new List<string>(messages);

            Assert.Equal(4, labelService.Count);
            Assert.Equal(4, qualityService.Count);
        }

        [Fact]
        public void A_retried_message_is_overtaken_by_later_ones()
        {
            var queue = new FakeQueue();
            queue.Send(new Message("m1", "order.created", "PO-1"));
            queue.Send(new Message("m2", "order.released", "PO-1"));

            var first = queue.Receive();
            queue.Abandon(first);                                      // m1 failed and goes back ...

            var order = new[] { queue.Receive().Message.Id, queue.Receive().Message.Id };
            _output.WriteLine("processing order: " + string.Join(", ", order));

            // ... behind m2. "released" is now processed before "created".
            Assert.Equal(new[] { "m2", "m1" }, order);
            // A consumer must cope with that: version numbers (module 24, exercise 6),
            // or "the event is a hint, fetch the current state".
        }

        [Fact]
        public void A_read_model_is_right_but_late()
        {
            // The ERP owns the order. The shop-floor screen reads from a copy that is updated by events.
            var events = new Queue<string>();
            var erpStatus = "Planned";
            var screenStatus = "Planned";

            erpStatus = "Released";                                    // the planner releases the order
            events.Enqueue("Released");                                // the event is on its way ...

            _output.WriteLine("ERP: " + erpStatus + ", screen: " + screenStatus);
            Assert.NotEqual(erpStatus, screenStatus);                  // ... and for a moment the two disagree

            screenStatus = events.Dequeue();                           // the event arrives

            Assert.Equal(erpStatus, screenStatus);                     // "eventually consistent"
        }

        [Fact]
        public void A_version_number_stops_the_lost_update()
        {
            // Two planners open the same order (quantity 100, version 1) and both press Save.
            var quantity = 100;
            var version = 1;

            bool Save(int newQuantity, int versionTheUserSaw)
            {
                // UPDATE Orders SET Quantity = @q, Version = Version + 1 WHERE OrderNo = @no AND Version = @seen
                if (version != versionTheUserSaw) return false;        // 0 rows affected
                quantity = newQuantity;
                version++;
                return true;
            }

            Assert.True(Save(120, versionTheUserSaw: 1));              // Ana saves first
            Assert.False(Save(80, versionTheUserSaw: 1));              // Ben's screen was stale: refused

            Assert.Equal(120, quantity);                               // Ana's change is not silently overwritten
            // Ben is shown the new state and decides again. That is optimistic concurrency.
        }
    }
}
