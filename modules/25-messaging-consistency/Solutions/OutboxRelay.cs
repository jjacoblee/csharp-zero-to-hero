using M25.Messaging.Support;

namespace M25.Messaging.Solutions
{
    /// <summary>
    /// The second half of the outbox pattern: a background job (a timer in a Windows service, or
    /// a BackgroundService) that calls DispatchPending every few seconds.
    /// </summary>
    public sealed class OutboxRelay
    {
        private readonly FakeDatabase _db;
        private readonly IBroker _broker;

        public OutboxRelay(FakeDatabase db, IBroker broker)
        {
            _db = db;
            _broker = broker;
        }

        // EXERCISE 2: Send the waiting outbox rows to the broker and return how many were sent.
        //   - Take at most batchSize rows from _db.ReadUnsent (they come oldest first).
        //   - For each row, in that order: publish its Message, THEN mark it as sent in a
        //     transaction of its own (tx.MarkSent(row.Sequence), Commit).
        //   - If the broker is down (BrokerUnavailableException): stop at once and return the
        //     count so far. The remaining rows stay unsent, and their order is kept.
        //   - Any other exception (for example Commit failing) goes through to the caller.
        public int DispatchPending(int batchSize)
        {
            var sent = 0;

            foreach (var row in _db.ReadUnsent(batchSize))
            {
                try
                {
                    _broker.Publish(row.Message);
                }
                catch (BrokerUnavailableException)
                {
                    break;
                }

                using (var tx = _db.Begin())
                {
                    tx.MarkSent(row.Sequence);
                    tx.Commit();
                }

                sent++;
            }

            return sent;
        }
    }
}
