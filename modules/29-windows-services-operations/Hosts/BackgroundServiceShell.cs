#if !NETFRAMEWORK
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
#if USE_SOLUTIONS
using M29.Operations.Solutions;
#else
using M29.Operations.Exercises;
#endif

namespace M29.Operations.Hosts
{
    /// <summary>
    /// The modern .NET shell: a BackgroundService (module 14). The host already does what
    /// ServiceRunner does (start in the background, cancel a token, wait with a timeout), so
    /// here only the loop is needed.
    ///
    ///     builder.Services.AddHostedService(sp => new WorkerBackgroundService(PollOnceAsync, onError));
    ///     builder.Services.AddWindowsService();      // package Microsoft.Extensions.Hosting.WindowsServices
    /// </summary>
    public sealed class WorkerBackgroundService : BackgroundService
    {
        private readonly Func<CancellationToken, Task> _work;
        private readonly Action<Exception> _onError;
        private readonly TimeSpan _interval;

        public WorkerBackgroundService(Func<CancellationToken, Task> work, Action<Exception> onError, TimeSpan interval)
        {
            _work = work;
            _onError = onError;
            _interval = interval;
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            return WorkerLoop.RunAsync(_work, _interval, Task.Delay, _onError, stoppingToken);
        }
    }
}
#endif
