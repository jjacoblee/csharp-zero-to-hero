using System.Collections.Generic;
using System.Threading;

namespace M30.ControlThreads.Solutions
{
    /// <summary>
    /// Tag changes arrive on many threads, a thousand a second. A screen may only be changed on its
    /// own UI thread, and repainting it a thousand times a second freezes it. So: remember the latest
    /// value of each tag, and keep at most ONE repaint waiting on the UI thread. When it runs, it takes
    /// everything that has piled up. Latest value wins.
    /// </summary>
    public sealed class ScreenUpdater
    {
        private readonly SynchronizationContext _ui;
        private readonly System.Action<IReadOnlyDictionary<string, double>> _repaint;
        private readonly object _gate = new object();
        private Dictionary<string, double> _pending = new Dictionary<string, double>();
        private bool _posted;

        /// <param name="ui">The UI thread's SynchronizationContext, captured on the UI thread at start-up.</param>
        /// <param name="repaint">Changes the controls. Must only ever run on the UI thread.</param>
        public ScreenUpdater(SynchronizationContext ui, System.Action<IReadOnlyDictionary<string, double>> repaint)
        {
            _ui = ui;
            _repaint = repaint;
        }

        // EXERCISE 5a: Called from any thread.
        //   Under the lock: store the value in _pending (a newer value replaces an older one).
        //   If no repaint is waiting (_posted is false): set _posted = true and, OUTSIDE the lock,
        //   _ui.Post(Flush, null). Otherwise do nothing more: the waiting repaint will pick it up.
        public void Set(string tag, double value)
        {
            bool post;
            lock (_gate)
            {
                _pending[tag] = value;
                post = !_posted;
                _posted = true;
            }

            if (post) _ui.Post(Flush, null);
        }

        // EXERCISE 5b: Runs on the UI thread.
        //   Under the lock: take _pending (swap in a new, empty dictionary) and set _posted = false.
        //   Outside the lock: if anything was taken, call _repaint with it.
        //   Clearing _posted BEFORE repainting means a value that arrives during the repaint posts a new one.
        private void Flush(object state)
        {
            Dictionary<string, double> batch;
            lock (_gate)
            {
                batch = _pending;
                _pending = new Dictionary<string, double>();
                _posted = false;
            }

            if (batch.Count > 0) _repaint(batch);
        }
    }
}
