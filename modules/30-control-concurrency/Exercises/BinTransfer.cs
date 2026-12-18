using System;
using System.Threading;
using M30.ControlThreads.Support;

namespace M30.ControlThreads.Exercises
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
            throw new NotImplementedException("TODO");
        }
    }
}
