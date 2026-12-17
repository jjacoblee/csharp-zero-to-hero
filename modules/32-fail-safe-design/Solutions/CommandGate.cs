using System;
using System.Collections.Generic;
using M32.FailSafe.Support;

namespace M32.FailSafe.Solutions
{
    /// <summary>
    /// Stands between a queue of commands and the machines. A queue delivers late (after an outage),
    /// twice (at-least-once delivery, module 25) and out of order (two senders, retries). For a
    /// command that moves something, each of those can hurt. The gate lets through only commands
    /// that are new, fresh and the latest for their target.
    /// </summary>
    public sealed class CommandGate
    {
        private readonly IWallClock _clock;
        private readonly object _gate = new object();
        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly Dictionary<string, long> _latest = new Dictionary<string, long>();

        public CommandGate(IWallClock clock)
        {
            _clock = clock;
        }

        // EXERCISE 3: What to do with a command that just came out of the queue. In this order:
        //   1. Its Id was decided before: Duplicate. (Remember every Id you decide about, whatever the verdict.)
        //   2. Now is later than CreatedUtc + TimeToLive: Expired.
        //   3. A command for the same Target with an equal or higher Sequence was already executed: Superseded.
        //   4. Otherwise Execute, and remember its Sequence as the latest for its Target.
        public CommandVerdict Decide(Command command)
        {
            lock (_gate)
            {
                if (!_seen.Add(command.Id)) return CommandVerdict.Duplicate;

                if (_clock.UtcNow > command.CreatedUtc + command.TimeToLive) return CommandVerdict.Expired;

                long latest;
                if (_latest.TryGetValue(command.Target, out latest) && latest >= command.Sequence)
                {
                    return CommandVerdict.Superseded;
                }

                _latest[command.Target] = command.Sequence;
                return CommandVerdict.Execute;
            }
        }
    }
}
