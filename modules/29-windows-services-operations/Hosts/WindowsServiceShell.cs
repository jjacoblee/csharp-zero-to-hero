#if NETFRAMEWORK
using System;
using System.ServiceProcess;
using System.Threading.Tasks;
#if USE_SOLUTIONS
using M29.Operations.Solutions;
#else
using M29.Operations.Exercises;
#endif

namespace M29.Operations.Hosts
{
    /// <summary>
    /// The .NET Framework shell: a Windows service. It is deliberately thin. Everything that can
    /// go wrong is in WorkerLoop and ServiceRunner, which have tests. This class only translates
    /// "Windows says start" and "Windows says stop".
    ///
    ///     static void Main() { ServiceBase.Run(new WorkerWindowsService(PollOnceAsync)); }
    ///
    ///     sc.exe create PlantWorker binPath= "C:\Services\PlantWorker\PlantWorker.exe" start= delayed-auto
    /// </summary>
    public sealed class WorkerWindowsService : ServiceBase
    {
        private readonly ServiceRunner _runner;

        public WorkerWindowsService(Func<System.Threading.CancellationToken, Task> work)
        {
            ServiceName = "PlantWorker";
            CanShutdown = true;

            _runner = new ServiceRunner(stop => WorkerLoop.RunAsync(
                work,
                TimeSpan.FromSeconds(5),
                Task.Delay,
                error => EventLog.WriteEntry(error.ToString(), System.Diagnostics.EventLogEntryType.Error),
                stop));
        }

        protected override void OnStart(string[] args)
        {
            _runner.Start();                                           // returns at once; Windows is waiting
        }

        protected override void OnStop()
        {
            RequestAdditionalTime(25000);                              // tell Windows how long this may take
            var clean = _runner.StopAsync(TimeSpan.FromSeconds(20)).GetAwaiter().GetResult();
            if (!clean) EventLog.WriteEntry("The work did not stop within 20 seconds.", System.Diagnostics.EventLogEntryType.Warning);
        }

        protected override void OnShutdown()
        {
            OnStop();                                                  // the server is going down: same thing
        }
    }
}
#endif
