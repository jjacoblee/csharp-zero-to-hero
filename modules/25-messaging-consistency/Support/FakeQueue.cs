using System.Collections.Generic;

namespace M25.Messaging.Support
{
    /// <summary>A message handed to a consumer, together with how often it has been handed out.</summary>
    public sealed class Delivery
    {
        public Delivery(Message message, int deliveryCount)
        {
            Message = message;
            DeliveryCount = deliveryCount;
        }

        public Message Message { get; }

        /// <summary>1 for the first delivery, 2 for the second, and so on.</summary>
        public int DeliveryCount { get; }
    }

    public sealed class DeadLetter
    {
        public DeadLetter(Message message, string reason)
        {
            Message = message;
            Reason = reason;
        }

        public Message Message { get; }

        public string Reason { get; }
    }

    /// <summary>
    /// A queue with the "receive, then settle" protocol of every real broker: a received message
    /// stays reserved for you until you say what became of it.
    ///   Complete   -> done, remove it
    ///   Abandon    -> give it back, deliver it again later (the delivery count goes up)
    ///   DeadLetter -> move it aside to the dead-letter queue, with a reason, for a human to look at
    /// </summary>
    public sealed class FakeQueue
    {
        private readonly LinkedList<Delivery> _waiting = new LinkedList<Delivery>();

        public List<Message> Completed { get; } = new List<Message>();

        public List<DeadLetter> DeadLetters { get; } = new List<DeadLetter>();

        public int Count => _waiting.Count;

        public void Send(Message message)
        {
            _waiting.AddLast(new Delivery(message, 1));
        }

        /// <summary>The next message, or null when the queue is empty.</summary>
        public Delivery Receive()
        {
            if (_waiting.Count == 0) return null;
            var delivery = _waiting.First.Value;
            _waiting.RemoveFirst();
            return delivery;
        }

        public void Complete(Delivery delivery)
        {
            Completed.Add(delivery.Message);
        }

        public void Abandon(Delivery delivery)
        {
            _waiting.AddLast(new Delivery(delivery.Message, delivery.DeliveryCount + 1));
        }

        public void DeadLetter(Delivery delivery, string reason)
        {
            DeadLetters.Add(new DeadLetter(delivery.Message, reason));
        }
    }
}
