using System;
using M25.Messaging.Support;

namespace M25.Messaging.Solutions
{
    /// <summary>Stores an order and announces it to the rest of the plant.</summary>
    public sealed class OrderService
    {
        private readonly FakeDatabase _db;

        public OrderService(FakeDatabase db)
        {
            _db = db;
        }

        // EXERCISE 1: Store the order AND a message that announces it, in ONE transaction:
        //     tx.AddOrder(order)
        //     tx.AddToOutbox(new Message(id: "order-placed:" + order.OrderNo, type: "order.placed", body: order.OrderNo))
        //   then Commit. Do not talk to a broker here at all: this class does not even have one.
        //   order is null -> ArgumentNullException, and nothing is stored.
        //   If Commit throws, let the exception through. The transaction must still be disposed.
        public void PlaceOrder(Order order)
        {
            if (order == null) throw new ArgumentNullException(nameof(order));

            using (var tx = _db.Begin())
            {
                tx.AddOrder(order);
                tx.AddToOutbox(new Message("order-placed:" + order.OrderNo, "order.placed", order.OrderNo));
                tx.Commit();
            }
        }
    }
}
