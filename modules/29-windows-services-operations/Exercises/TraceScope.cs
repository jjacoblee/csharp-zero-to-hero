using System;
using System.Threading;

namespace M29.Operations.Exercises
{
    /// <summary>
    /// The trace context has to be at hand wherever a log line is written or a call goes out,
    /// twenty method calls deep. Passing it as a parameter through all of them is not realistic.
    /// AsyncLocal is a variable that belongs to the current chain of async calls: it follows the
    /// work across every await and into every task started from it, and two requests that run at
    /// the same time each see their own value.
    /// </summary>
    public static class TraceScope
    {
        private static readonly AsyncLocal<TraceContext> Ambient = new AsyncLocal<TraceContext>();

        /// <summary>Given: the trace context of the work that is running right now, or null.</summary>
        public static TraceContext Current
        {
            get { return Ambient.Value; }
        }

        private sealed class Restorer : IDisposable
        {
            private readonly TraceContext _previous;

            public Restorer(TraceContext previous)
            {
                _previous = previous;
            }

            // EXERCISE 6a: The end of a scope: put the previous context back into Ambient.Value.
            public void Dispose()
            {
                throw new NotImplementedException("TODO");
            }
        }

        // EXERCISE 6b: Make 'context' the current one, and return an object whose Dispose puts
        // back what was current BEFORE. Remember the old value first, then set Ambient.Value,
        // then return new Restorer(previous).
        public static IDisposable Begin(TraceContext context)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 6c: Put the ids in front of a log message, so that every line can be found by its trace:
        //   with a current context:   "[trace=<TraceId> span=<SpanId>] <message>"
        //   without one:              "[trace=-] <message>"
        public static string Format(string message)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
