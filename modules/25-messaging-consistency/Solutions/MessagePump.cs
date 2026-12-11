using System;
using M25.Messaging.Support;

namespace M25.Messaging.Solutions
{
    /// <summary>Takes messages off a queue and decides what happens to each one.</summary>
    public sealed class MessagePump
    {
        private readonly FakeQueue _queue;
        private readonly int _maxDeliveries;
        private readonly Action<Message> _handler;

        public MessagePump(FakeQueue queue, int maxDeliveries, Action<Message> handler)
        {
            _queue = queue;
            _maxDeliveries = maxDeliveries;
            _handler = handler;
        }

        // EXERCISE 4: Process one message. Return false when the queue is empty, otherwise true.
        //   Receive a delivery, call _handler(delivery.Message), then settle the delivery:
        //     handler returns normally          -> Complete
        //     handler throws InvalidMessageException
        //                                       -> DeadLetter with the exception's Message as reason
        //                                          (it can never work: do not try again)
        //     handler throws anything else      -> if delivery.DeliveryCount has reached _maxDeliveries:
        //                                            DeadLetter with reason
        //                                            "gave up after N deliveries: <exception message>"
        //                                          otherwise Abandon (it will be delivered again)
        //   Every received message must be settled exactly once. No exception leaves this method.
        public bool ProcessOne()
        {
            var delivery = _queue.Receive();
            if (delivery == null) return false;

            try
            {
                _handler(delivery.Message);
                _queue.Complete(delivery);
            }
            catch (InvalidMessageException error)
            {
                _queue.DeadLetter(delivery, error.Message);
            }
            catch (Exception error)
            {
                if (delivery.DeliveryCount >= _maxDeliveries)
                {
                    _queue.DeadLetter(delivery, "gave up after " + delivery.DeliveryCount + " deliveries: " + error.Message);
                }
                else
                {
                    _queue.Abandon(delivery);
                }
            }

            return true;
        }
    }
}
