using System;
using System.Collections.Generic;

namespace M26.Workflows.Support
{
    /// <summary>Where a production order is in its life.</summary>
    public enum OrderState
    {
        Planned,
        Released,
        Running,
        Paused,
        Completed,
        Cancelled,
    }

    /// <summary>The things that can happen to a production order.</summary>
    public enum OrderTrigger
    {
        Release,
        Start,
        Pause,
        Resume,
        Complete,
        Cancel,
    }

    /// <summary>The trigger is not allowed in the current state at all ("Start" on a completed order).</summary>
    public sealed class InvalidTransitionException : InvalidOperationException
    {
        public InvalidTransitionException(OrderState state, OrderTrigger trigger)
            : base("Cannot " + trigger + " an order that is " + state + ".")
        {
            State = state;
            Trigger = trigger;
        }

        public OrderState State { get; }

        public OrderTrigger Trigger { get; }
    }

    /// <summary>The trigger is allowed in this state, but a business condition is not met.</summary>
    public sealed class GuardFailedException : InvalidOperationException
    {
        public GuardFailedException(string message)
            : base(message)
        {
        }
    }

    /// <summary>Somebody else kept changing the row; we gave up after several attempts.</summary>
    public sealed class ConcurrencyException : Exception
    {
        public ConcurrencyException(string message)
            : base(message)
        {
        }
    }

    /// <summary>One line of an order's history: it went from one state to another, and when.</summary>
    public sealed class Transition
    {
        public Transition(OrderState from, OrderTrigger trigger, OrderState to, DateTime at)
        {
            From = from;
            Trigger = trigger;
            To = to;
            At = at;
        }

        public OrderState From { get; }

        public OrderTrigger Trigger { get; }

        public OrderState To { get; }

        public DateTime At { get; }

        public override string ToString()
        {
            return From + " -" + Trigger + "-> " + To;
        }
    }

    public sealed class ProductionOrder
    {
        public ProductionOrder(string orderNo, int plannedQuantity)
        {
            OrderNo = orderNo;
            PlannedQuantity = plannedQuantity;
            State = OrderState.Planned;
            History = new List<Transition>();
        }

        public string OrderNo { get; }

        public OrderState State { get; set; }

        public int PlannedQuantity { get; set; }

        public int ProducedQuantity { get; set; }

        /// <summary>True when the warehouse has confirmed that the material is at the line.</summary>
        public bool MaterialAvailable { get; set; }

        public List<Transition> History { get; }
    }

    /// <summary>
    /// The transition table as DATA: a dictionary of dictionaries. Exercise 1 writes the same
    /// rules as a switch. Exercises 2 and 3 use this one, so that they do not depend on exercise 1.
    /// </summary>
    public static class OrderRules
    {
        private static readonly Dictionary<OrderState, Dictionary<OrderTrigger, OrderState>> Table =
            new Dictionary<OrderState, Dictionary<OrderTrigger, OrderState>>
            {
                [OrderState.Planned] = new Dictionary<OrderTrigger, OrderState>
                {
                    [OrderTrigger.Release] = OrderState.Released,
                    [OrderTrigger.Cancel] = OrderState.Cancelled,
                },
                [OrderState.Released] = new Dictionary<OrderTrigger, OrderState>
                {
                    [OrderTrigger.Start] = OrderState.Running,
                    [OrderTrigger.Cancel] = OrderState.Cancelled,
                },
                [OrderState.Running] = new Dictionary<OrderTrigger, OrderState>
                {
                    [OrderTrigger.Pause] = OrderState.Paused,
                    [OrderTrigger.Complete] = OrderState.Completed,
                },
                [OrderState.Paused] = new Dictionary<OrderTrigger, OrderState>
                {
                    [OrderTrigger.Resume] = OrderState.Running,
                    [OrderTrigger.Cancel] = OrderState.Cancelled,
                },
            };

        /// <summary>The state after the trigger, or null when the trigger is not allowed in that state.</summary>
        public static OrderState? Next(OrderState state, OrderTrigger trigger)
        {
            Dictionary<OrderTrigger, OrderState> row;
            OrderState next;
            if (Table.TryGetValue(state, out row) && row.TryGetValue(trigger, out next)) return next;
            return null;
        }
    }

    /// <summary>What the Orders table stores for one order: its state and a version number.</summary>
    public sealed class OrderRow
    {
        public OrderRow(string orderNo, OrderState state, int version)
        {
            OrderNo = orderNo;
            State = state;
            Version = version;
        }

        public string OrderNo { get; }

        public OrderState State { get; }

        /// <summary>Goes up by one with every update. In SQL Server a rowversion column does the same job.</summary>
        public int Version { get; }
    }

    /// <summary>
    /// Stands in for an Orders table in SQL Server. The interesting method is TryUpdate, which
    /// behaves like
    /// <c>UPDATE Orders SET State = @new, Version = Version + 1 WHERE OrderNo = @no AND Version = @expected</c>
    /// and tells you whether a row was changed.
    /// </summary>
    public sealed class FakeOrderTable
    {
        private readonly Dictionary<string, OrderRow> _rows = new Dictionary<string, OrderRow>();

        /// <summary>Test hook: runs just before each TryUpdate, to play "another user got in first".</summary>
        public Action<FakeOrderTable> BeforeUpdate { get; set; }

        public int ReadCount { get; private set; }

        public int UpdateAttempts { get; private set; }

        public void Insert(string orderNo, OrderState state)
        {
            _rows.Add(orderNo, new OrderRow(orderNo, state, 1));
        }

        /// <summary>A snapshot of the row as it is now, or null when there is no such order.</summary>
        public OrderRow Read(string orderNo)
        {
            ReadCount++;
            OrderRow row;
            return _rows.TryGetValue(orderNo, out row) ? row : null;
        }

        /// <summary>
        /// Changes the state only if the row still has the version you read. Returns false, and
        /// changes nothing, when somebody else updated the row in the meantime.
        /// </summary>
        public bool TryUpdate(string orderNo, int expectedVersion, OrderState newState)
        {
            UpdateAttempts++;

            var hook = BeforeUpdate;
            if (hook != null) hook(this);

            OrderRow row;
            if (!_rows.TryGetValue(orderNo, out row) || row.Version != expectedVersion) return false;

            _rows[orderNo] = new OrderRow(orderNo, newState, row.Version + 1);
            return true;
        }

        /// <summary>For tests: change a row the way another user or service would, version included.</summary>
        public void ChangeBehindYourBack(string orderNo, OrderState newState)
        {
            var row = _rows[orderNo];
            _rows[orderNo] = new OrderRow(orderNo, newState, row.Version + 1);
        }
    }
}
