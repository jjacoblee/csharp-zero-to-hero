using System;
using System.Collections.Generic;
using System.Linq;

namespace M25.Messaging.Support
{
    public sealed class Order
    {
        public Order(string orderNo, string material, int quantity)
        {
            OrderNo = orderNo;
            Material = material;
            Quantity = quantity;
        }

        public string OrderNo { get; }

        public string Material { get; }

        public int Quantity { get; }
    }

    /// <summary>A row of the outbox table: a message that still has to be sent, or was sent.</summary>
    public sealed class OutboxRow
    {
        public OutboxRow(long sequence, Message message)
        {
            Sequence = sequence;
            Message = message;
        }

        /// <summary>Counts up with every row (an IDENTITY column in SQL Server). Gives the sending order.</summary>
        public long Sequence { get; }

        public Message Message { get; }

        public bool Sent { get; internal set; }
    }

    /// <summary>
    /// A stand-in for SQL Server with the one feature this module is about: a TRANSACTION.
    /// Everything done through a Transaction becomes visible together at Commit, or not at all.
    /// Tables: Orders, Outbox, Inbox (ids of processed messages) and Stock.
    /// </summary>
    public sealed class FakeDatabase
    {
        private readonly List<Order> _orders = new List<Order>();
        private readonly List<OutboxRow> _outbox = new List<OutboxRow>();
        private readonly HashSet<string> _inbox = new HashSet<string>();
        private readonly Dictionary<string, int> _stock = new Dictionary<string, int>();

        public IReadOnlyList<Order> Orders => _orders;

        public IReadOnlyList<OutboxRow> Outbox => _outbox;

        public IReadOnlyCollection<string> Inbox => _inbox;

        /// <summary>Test hook: the next Commit fails, as if the connection dropped at that moment.</summary>
        public bool FailNextCommit { get; set; }

        public int CommitCount { get; private set; }

        public int StockOf(string material)
        {
            return _stock.TryGetValue(material, out var quantity) ? quantity : 0;
        }

        /// <summary>Rows that were not sent yet, oldest first, at most `max` of them.</summary>
        public List<OutboxRow> ReadUnsent(int max)
        {
            return _outbox.Where(row => !row.Sent).OrderBy(row => row.Sequence).Take(max).ToList();
        }

        public Transaction Begin()
        {
            return new Transaction(this);
        }

        /// <summary>A unit of work. Nothing it does is visible to anyone until Commit succeeds.</summary>
        public sealed class Transaction : IDisposable
        {
            private readonly FakeDatabase _db;
            private readonly List<Action> _pending = new List<Action>();
            private readonly HashSet<string> _pendingInbox = new HashSet<string>();
            private bool _finished;

            internal Transaction(FakeDatabase db)
            {
                _db = db;
            }

            public void AddOrder(Order order)
            {
                _pending.Add(() => _db._orders.Add(order));
            }

            public void AddToOutbox(Message message)
            {
                _pending.Add(() => _db._outbox.Add(new OutboxRow(_db._outbox.Count + 1, message)));
            }

            public void MarkSent(long sequence)
            {
                _pending.Add(() => _db._outbox.Single(row => row.Sequence == sequence).Sent = true);
            }

            /// <summary>Records a processed message id. False when it was recorded before: a duplicate.</summary>
            public bool TryAddToInbox(string messageId)
            {
                if (_db._inbox.Contains(messageId) || !_pendingInbox.Add(messageId)) return false;
                _pending.Add(() => _db._inbox.Add(messageId));
                return true;
            }

            public void ChangeStock(string material, int delta)
            {
                _pending.Add(() => _db._stock[material] = _db.StockOf(material) + delta);
            }

            /// <summary>Makes everything visible at once. If it throws, NOTHING was stored.</summary>
            public void Commit()
            {
                if (_finished) throw new InvalidOperationException("This transaction is already finished.");
                _finished = true;

                if (_db.FailNextCommit)
                {
                    _db.FailNextCommit = false;
                    throw new InvalidOperationException("The connection to the database was lost during commit.");
                }

                foreach (var change in _pending) change();
                _db.CommitCount++;
            }

            /// <summary>Leaving the using block without Commit throws the pending changes away (rollback).</summary>
            public void Dispose()
            {
                _finished = true;
                _pending.Clear();
            }
        }
    }

    public sealed class FakeBroker : IBroker
    {
        public List<Message> Published { get; } = new List<Message>();

        /// <summary>Test hook: return true to make Publish fail for that message.</summary>
        public Func<Message, bool> IsDown { get; set; } = _ => false;

        public void Publish(Message message)
        {
            if (IsDown(message)) throw new BrokerUnavailableException();
            Published.Add(message);
        }
    }
}
