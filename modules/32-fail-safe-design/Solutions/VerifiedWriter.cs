using System;
using System.Threading;
using System.Threading.Tasks;
using M32.FailSafe.Support;

namespace M32.FailSafe.Solutions
{
    /// <summary>
    /// "The write succeeded" means the PLC acknowledged the message. It does not mean the value is
    /// there: the PLC may clamp it, ignore it (panel in local mode) or overwrite it in the next scan.
    /// So write, read it back, compare, and say plainly what happened.
    /// </summary>
    public sealed class VerifiedWriter
    {
        private readonly ITagDevice _device;
        private readonly int _attempts;
        private readonly double _tolerance;

        public VerifiedWriter(ITagDevice device, int attempts, double tolerance)
        {
            if (attempts < 1) throw new ArgumentOutOfRangeException("attempts");
            _device = device;
            _attempts = attempts;
            _tolerance = tolerance;
        }

        // EXERCISE 4: Write, read back, compare. Up to 'attempts' times.
        //   Each attempt: write; read the tag back; |readBack - value| <= tolerance: Verified (with this attempt's number).
        //   A DeviceException in an attempt: remember its message, go on to the next attempt.
        //   Cancellation is not a device error: let OperationCanceledException out.
        //   All attempts used up:
        //     - the last attempt failed with an exception: Failed
        //     - otherwise: Mismatch (it wrote and read fine, but the value is not what was asked)
        //   ReadBack is the last value read (NaN if none was), Error the last error message (or null).
        public async Task<WriteResult> WriteAsync(string tag, double value, CancellationToken cancel)
        {
            var readBack = double.NaN;
            string error = null;
            var lastFailed = false;

            for (var attempt = 1; attempt <= _attempts; attempt++)
            {
                try
                {
                    await _device.WriteAsync(tag, value, cancel).ConfigureAwait(false);
                    readBack = await _device.ReadAsync(tag, cancel).ConfigureAwait(false);
                    lastFailed = false;

                    if (Math.Abs(readBack - value) <= _tolerance)
                    {
                        return new WriteResult(WriteOutcome.Verified, attempt, readBack, error);
                    }
                }
                catch (DeviceException failure)
                {
                    error = failure.Message;
                    lastFailed = true;
                }
            }

            var outcome = lastFailed ? WriteOutcome.Failed : WriteOutcome.Mismatch;
            return new WriteResult(outcome, _attempts, readBack, error);
        }
    }
}
