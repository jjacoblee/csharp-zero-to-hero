using System;
using System.Collections.Generic;
using System.Linq;
using M32.FailSafe.Support;

namespace M32.FailSafe.Solutions
{
    /// <summary>
    /// Two steps for a command that moves something: first SELECT the device (the screen then shows
    /// it highlighted, and nobody else can select it), then OPERATE within a short time. A wrong
    /// click on the wrong row cannot start a conveyor on its own. Power-grid SCADA (IEC 61850,
    /// DNP3) has worked this way for decades.
    /// </summary>
    public sealed class SelectBeforeOperate
    {
        public static readonly TimeSpan SelectTimeout = TimeSpan.FromSeconds(30);

        private readonly ISwitchgear _switchgear;
        private readonly IMonotonicClock _clock;
        private readonly object _gate = new object();
        private readonly Dictionary<string, Selection> _byDevice = new Dictionary<string, Selection>();

        public SelectBeforeOperate(ISwitchgear switchgear, IMonotonicClock clock)
        {
            _switchgear = switchgear;
            _clock = clock;
        }

        // EXERCISE 2a: Select a device for one operator.
        //   - Someone ELSE holds a selection of this device that has not expired: return null.
        //   - Otherwise (nobody, expired, or the same operator again): store a new Selection with a new
        //     token (Guid.NewGuid().ToString("N")) and the monotonic time, and return the token.
        public string Select(string device, string operatorName)
        {
            lock (_gate)
            {
                Selection held;
                var taken = _byDevice.TryGetValue(device, out held) && !IsExpired(held);
                if (taken && held.Operator != operatorName) return null;

                var token = Guid.NewGuid().ToString("N");
                _byDevice[device] = new Selection(token, device, operatorName, _clock.Elapsed);
                return token;
            }
        }

        // EXERCISE 2b: Operate with a token, once.
        //   - No selection has this token: NotSelected.
        //   - It has expired: remove it; Expired.
        //   - It is for another device: WrongDevice. For another operator: WrongOperator.
        //   - Otherwise remove it (a token works once), operate the switchgear, Done.
        public OperateResult Operate(string token, string device, string operatorName, string command)
        {
            lock (_gate)
            {
                var selection = _byDevice.Values.FirstOrDefault(s => s.Token == token);
                if (selection == null) return OperateResult.NotSelected;

                if (IsExpired(selection))
                {
                    _byDevice.Remove(selection.Device);
                    return OperateResult.Expired;
                }

                if (selection.Device != device) return OperateResult.WrongDevice;
                if (selection.Operator != operatorName) return OperateResult.WrongOperator;

                _byDevice.Remove(device);
                _switchgear.Operate(device, command);
                return OperateResult.Done;
            }
        }

        public void Cancel(string token)
        {
            lock (_gate)
            {
                var selection = _byDevice.Values.FirstOrDefault(s => s.Token == token);
                if (selection != null) _byDevice.Remove(selection.Device);
            }
        }

        private bool IsExpired(Selection selection)
        {
            return _clock.Elapsed - selection.SelectedAt > SelectTimeout;
        }

        private sealed class Selection
        {
            public Selection(string token, string device, string op, TimeSpan selectedAt)
            {
                Token = token;
                Device = device;
                Operator = op;
                SelectedAt = selectedAt;
            }

            public string Token { get; }

            public string Device { get; }

            public string Operator { get; }

            public TimeSpan SelectedAt { get; }
        }
    }
}
