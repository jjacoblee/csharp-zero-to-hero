using System;
using M33.RunningPlant.Support;

namespace M33.RunningPlant.Solutions
{
    /// <summary>
    /// A release with a way back. The new version is installed NEXT TO the running one, started,
    /// and checked; only then does the traffic switch, in one step. For a while after the switch the
    /// error rate is watched, and if it is bad the traffic switches back, also in one step. The old
    /// version stays installed for a manual rollback later. Blue/green deployment.
    /// </summary>
    public sealed class ReleaseSwitcher
    {
        private readonly ISlotHost _host;
        private readonly int _healthChecks;
        private readonly int _healthyInARow;
        private readonly int _watchChecks;
        private readonly double _maxErrorRate;

        public ReleaseSwitcher(ISlotHost host, int healthChecks, int healthyInARow, int watchChecks, double maxErrorRate)
        {
            _host = host;
            _healthChecks = healthChecks;
            _healthyInARow = healthyInARow;
            _watchChecks = watchChecks;
            _maxErrorRate = maxErrorRate;
        }

        public static string Other(string slot)
        {
            return slot == "blue" ? "green" : "blue";
        }

        // EXERCISE 5a: Release a version.
        //   1. previous = the active slot; idle = the other one. Install the version in idle, start it.
        //   2. Ask idle's health up to healthChecks times, counting healthy answers IN A ROW (an
        //      unhealthy one resets the count). Stop asking once healthyInARow is reached.
        //      Never reached: stop idle; NeverHealthy. The traffic never moved.
        //   3. Route to idle.
        //   4. Watch: watchChecks times, read idle's error rate. Above maxErrorRate: route back to
        //      previous, stop idle, RolledBack.
        //   5. Completed. Leave the previous slot installed and running, for a quick manual rollback.
        //   Return a ReleaseResult with the active slot and the version in it.
        public ReleaseResult Release(string version)
        {
            var previous = _host.ActiveSlot;
            var idle = Other(previous);
            _host.Install(idle, version);
            _host.Start(idle);

            var inARow = 0;
            for (var check = 0; check < _healthChecks && inARow < _healthyInARow; check++)
            {
                inARow = _host.IsHealthy(idle) ? inARow + 1 : 0;
            }

            if (inARow < _healthyInARow)
            {
                _host.Stop(idle);
                return Result(ReleaseOutcome.NeverHealthy);
            }

            _host.RouteTo(idle);

            for (var check = 0; check < _watchChecks; check++)
            {
                if (_host.ErrorRate(idle) > _maxErrorRate)
                {
                    _host.RouteTo(previous);
                    _host.Stop(idle);
                    return Result(ReleaseOutcome.RolledBack);
                }
            }

            return Result(ReleaseOutcome.Completed);
        }

        // EXERCISE 5b: A person decides to go back, an hour later.
        //   - The other slot is empty: false.
        //   - Otherwise start it (it may have been stopped), route to it, return true.
        public bool Rollback()
        {
            var other = Other(_host.ActiveSlot);
            if (_host.VersionIn(other) == null) return false;

            _host.Start(other);
            _host.RouteTo(other);
            return true;
        }

        private ReleaseResult Result(ReleaseOutcome outcome)
        {
            return new ReleaseResult(outcome, _host.ActiveSlot, _host.VersionIn(_host.ActiveSlot));
        }
    }
}
