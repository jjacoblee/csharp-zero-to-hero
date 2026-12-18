using System;
using System.Threading;
using M30.ControlThreads.Support;

namespace M30.ControlThreads.Solutions
{
    /// <summary>
    /// Moves stock from one bin to another. Both bins must be locked, so that nobody sees the stock
    /// in neither bin or in both. Two people moving A to B and B to A at the same moment is the
    /// textbook deadlock. Two rules prevent it: always lock in the same order, and never wait for ever.
    /// </summary>
    public static class BinTransfer
    {
        // EXERCISE 6: Move 'quantity' from 'from' to 'to'.
        //   - from and to are the same bin: throw ArgumentException.
        //   - first = the bin with the LOWER Id, second = the other. Lock first, then second.
        //     Everybody who follows this rule takes locks in the same order, so a circle cannot form.
        //   - Take each lock with Monitor.TryEnter(bin.Gate, timeout, ref taken). Not taken within
        //     the timeout: release what you hold and return TransferResult.TimedOut.
        //   - Holding both: not enough in 'from' -> NotEnoughStock. Otherwise move it -> Moved.
        //   - Release every lock you took in a finally block (Monitor.Exit), second one first.
        public static TransferResult TryMove(Bin from, Bin to, int quantity, TimeSpan timeout)
        {
            if (from == to || from.Id == to.Id) throw new ArgumentException("Cannot move stock from a bin to itself.");

            var first = from.Id < to.Id ? from : to;
            var second = first == from ? to : from;
            bool tookFirst = false, tookSecond = false;

            try
            {
                Monitor.TryEnter(first.Gate, timeout, ref tookFirst);
                if (!tookFirst) return TransferResult.TimedOut;

                Monitor.TryEnter(second.Gate, timeout, ref tookSecond);
                if (!tookSecond) return TransferResult.TimedOut;

                if (from.Quantity < quantity) return TransferResult.NotEnoughStock;

                from.Quantity -= quantity;
                to.Quantity += quantity;
                return TransferResult.Moved;
            }
            finally
            {
                if (tookSecond) Monitor.Exit(second.Gate);
                if (tookFirst) Monitor.Exit(first.Gate);
            }
        }
    }
}
