using System;

namespace M28.Devices.Solutions
{
    /// <summary>
    /// A sensor is read ten times a second and hardly ever changes. Storing and sending every
    /// reading is waste. Report a value only when it has moved enough to matter (the deadband),
    /// or when it has been silent for so long that people would wonder whether it is alive.
    /// One instance watches one signal.
    /// </summary>
    public sealed class ReportByException
    {
        private readonly double _deadband;
        private readonly TimeSpan _maxSilence;
        private bool _hasReported;
        private double _lastReported;
        private DateTime _lastReportedAt;

        public ReportByException(double deadband, TimeSpan maxSilence)
        {
            _deadband = deadband;
            _maxSilence = maxSilence;
        }

        // EXERCISE 4: Should this value be reported? Report (return true) when
        //   - nothing has been reported yet, or
        //   - the value differs from the last REPORTED value by the deadband or more
        //     (Math.Abs, so that up and down both count), or
        //   - the last report is _maxSilence or longer ago.
        // Whenever you return true, remember this value and 'now' as the last report.
        // When you return false, remember nothing.
        public bool ShouldReport(double value, DateTime now)
        {
            var report = !_hasReported
                || Math.Abs(value - _lastReported) >= _deadband
                || now - _lastReportedAt >= _maxSilence;

            if (report)
            {
                _hasReported = true;
                _lastReported = value;
                _lastReportedAt = now;
            }

            return report;
        }
    }
}
