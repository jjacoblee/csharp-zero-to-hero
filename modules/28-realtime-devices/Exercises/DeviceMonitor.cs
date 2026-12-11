using System;
using System.Collections.Generic;
using M28.Devices.Support;

namespace M28.Devices.Exercises
{
    /// <summary>
    /// A value on a screen is only worth something if you know that its source is still alive.
    /// The monitor notes when each device was last heard from, turns that into a status, and
    /// reports each CHANGE of status exactly once.
    /// </summary>
    public sealed class DeviceMonitor
    {
        private readonly TimeSpan _staleAfter;
        private readonly TimeSpan _offlineAfter;
        private readonly SortedDictionary<string, DateTime> _lastSeen = new SortedDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly Dictionary<string, DeviceStatus> _announced = new Dictionary<string, DeviceStatus>();

        public DeviceMonitor(TimeSpan staleAfter, TimeSpan offlineAfter)
        {
            _staleAfter = staleAfter;
            _offlineAfter = offlineAfter;
        }

        // EXERCISE 7a: A message (data or a heartbeat) arrived from this device. Remember when.
        public void Seen(string deviceId, DateTime now)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 7b: The device's status at the moment 'now'.
        //   never seen                                  -> Unknown
        //   silent for less than _staleAfter            -> Online
        //   silent for less than _offlineAfter          -> Stale
        //   otherwise                                   -> Offline
        public DeviceStatus StatusOf(string deviceId, DateTime now)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 7c: Called by a timer. For every device that was ever seen (in the order of
        // _lastSeen), compare its status now with the status that was last ANNOUNCED for it in
        // _announced (Unknown if there is none). Different -> add
        // new StatusChange(id, announced, current) to the result and remember the new status.
        // A second call at the same moment returns an empty list.
        public List<StatusChange> TakeChanges(DateTime now)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
