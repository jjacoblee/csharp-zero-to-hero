using System;
using System.Collections.Generic;
using M28.Devices.Support;

namespace M28.Devices.Solutions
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
            _lastSeen[deviceId] = now;
        }

        // EXERCISE 7b: The device's status at the moment 'now'.
        //   never seen                                  -> Unknown
        //   silent for less than _staleAfter            -> Online
        //   silent for less than _offlineAfter          -> Stale
        //   otherwise                                   -> Offline
        public DeviceStatus StatusOf(string deviceId, DateTime now)
        {
            DateTime seen;
            if (!_lastSeen.TryGetValue(deviceId, out seen)) return DeviceStatus.Unknown;

            var silence = now - seen;
            if (silence < _staleAfter) return DeviceStatus.Online;
            if (silence < _offlineAfter) return DeviceStatus.Stale;
            return DeviceStatus.Offline;
        }

        // EXERCISE 7c: Called by a timer. For every device that was ever seen (in the order of
        // _lastSeen), compare its status now with the status that was last ANNOUNCED for it in
        // _announced (Unknown if there is none). Different -> add
        // new StatusChange(id, announced, current) to the result and remember the new status.
        // A second call at the same moment returns an empty list.
        public List<StatusChange> TakeChanges(DateTime now)
        {
            var changes = new List<StatusChange>();

            foreach (var deviceId in _lastSeen.Keys)
            {
                var current = StatusOf(deviceId, now);

                DeviceStatus announced;
                if (!_announced.TryGetValue(deviceId, out announced)) announced = DeviceStatus.Unknown;

                if (current != announced)
                {
                    changes.Add(new StatusChange(deviceId, announced, current));
                    _announced[deviceId] = current;
                }
            }

            return changes;
        }
    }
}
