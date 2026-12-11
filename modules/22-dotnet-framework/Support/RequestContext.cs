using System;
using System.Collections.Concurrent;
using System.Threading;

namespace M22.NetFramework.Support
{
    /// <summary>
    /// Behaves like the SynchronizationContext of classic ASP.NET, WinForms and WPF for the one
    /// thing that matters here: code that awaits "inside" it is continued ON ITS ONE THREAD.
    /// If that thread is busy (for example blocked in .Result), the continuation waits forever.
    /// ASP.NET Core and console apps have no such context, which is why the famous deadlock does
    /// not happen there.
    /// </summary>
    public sealed class RequestContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<Action> _work = new BlockingCollection<Action>();
        private readonly Thread _thread;

        public RequestContext()
        {
            _thread = new Thread(Pump) { IsBackground = true, Name = "request thread" };
            _thread.Start();
        }

        public int ThreadId { get { return _thread.ManagedThreadId; } }

        /// <summary>await uses this to schedule "the rest of the method".</summary>
        public override void Post(SendOrPostCallback callback, object state)
        {
            _work.Add(() => callback(state));
        }

        /// <summary>
        /// Runs the work on the request thread and waits for it. Returns false when it did not
        /// finish in time, which in this module means: deadlock.
        /// </summary>
        public bool TryRun(Action work, TimeSpan timeout)
        {
            var done = new ManualResetEventSlim();
            Exception error = null;
            _work.Add(() =>
            {
                try { work(); }
                catch (Exception ex) { error = ex; }
                finally { done.Set(); }
            });

            if (!done.Wait(timeout)) return false;
            if (error != null) throw new InvalidOperationException("The work on the request thread failed: " + error.GetBaseException().Message, error.GetBaseException());
            return true;
        }

        private void Pump()
        {
            SetSynchronizationContext(this);
            foreach (var action in _work.GetConsumingEnumerable())
            {
                action();
            }
        }

        public void Dispose()
        {
            _work.CompleteAdding();
        }
    }
}
