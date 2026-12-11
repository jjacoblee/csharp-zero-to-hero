using System;
using M25.Messaging.Support;

namespace M25.Messaging.Solutions
{
    /// <summary>The receiving side: processes each message exactly once, however often it arrives.</summary>
    public sealed class InboxConsumer
    {
        private readonly FakeDatabase _db;

        public InboxConsumer(FakeDatabase db)
        {
            _db = db;
        }

        // EXERCISE 3: Apply `effect` for this message once. In ONE transaction:
        //   - tx.TryAddToInbox(message.Id) is false -> the message was processed before:
        //     return false, change nothing.
        //   - otherwise run effect(tx), Commit, and return true.
        //   If effect or Commit throws, let the exception through. Nothing may be stored then,
        //   in particular NOT the inbox entry, so that the next delivery can try again.
        public bool Handle(Message message, Action<FakeDatabase.Transaction> effect)
        {
            using (var tx = _db.Begin())
            {
                if (!tx.TryAddToInbox(message.Id)) return false;

                effect(tx);
                tx.Commit();
                return true;
            }
        }
    }
}
