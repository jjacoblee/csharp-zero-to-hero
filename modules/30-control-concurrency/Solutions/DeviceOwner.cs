using System;
using System.Threading;
using System.Threading.Tasks;
using M30.ControlThreads.Support;

namespace M30.ControlThreads.Solutions
{
    /// <summary>
    /// The only code that talks to one device. Everyone else (the poller, the HMI's "write setpoint"
    /// button, a recipe download) hands it a request and awaits the answer. Requests are carried out
    /// one at a time, in the order they arrived, so two of them can never be on the wire together.
    /// This is the actor model, or the "single writer" rule, in thirty lines.
    /// </summary>
    public sealed class DeviceOwner
    {
        private readonly IDeviceConnection _device;
        private readonly Mailbox<Request> _mailbox = new Mailbox<Request>();

        public DeviceOwner(IDeviceConnection device)
        {
            _device = device;
        }

        /// <summary>One request: what to do with the device, and where to put the answer.</summary>
        private sealed class Request
        {
            public Func<IDeviceConnection, CancellationToken, Task<ushort>> Action;
            public TaskCompletionSource<ushort> Answer;
        }

        public Task<ushort> ReadAsync(int register)
        {
            return Ask((device, cancel) => device.ReadAsync(register, cancel));
        }

        public Task WriteAsync(int register, ushort value)
        {
            return Ask(async (device, cancel) =>
            {
                await device.WriteAsync(register, value, cancel).ConfigureAwait(false);
                return value;
            });
        }

        // EXERCISE 1a: Hand a request to the owner and return the task the caller will await.
        //   - Create a TaskCompletionSource<ushort> with TaskCreationOptions.RunContinuationsAsynchronously.
        //   - Put a Request (the action and that answer) in the mailbox with _mailbox.Post.
        //   - Post returned false (the owner has stopped): return a task that fails with
        //     ObjectDisposedException("DeviceOwner") instead.
        //   - Return answer.Task. Do NOT touch the device here: this runs on the caller's thread.
        private Task<ushort> Ask(Func<IDeviceConnection, CancellationToken, Task<ushort>> action)
        {
            var answer = new TaskCompletionSource<ushort>(TaskCreationOptions.RunContinuationsAsynchronously);
            var request = new Request { Action = action, Answer = answer };

            if (!_mailbox.Post(request))
            {
                answer.SetException(new ObjectDisposedException("DeviceOwner"));
            }

            return answer.Task;
        }

        // EXERCISE 1b: The owner's loop. It is the ONLY code that calls _device.
        //   loop:
        //     - take the next request: await _mailbox.TakeAsync(stop).
        //       OperationCanceledException there means "stop": leave the loop.
        //     - run it: await request.Action(_device, stop), and put the result in request.Answer.
        //       If it throws, put the exception in request.Answer instead, and carry on with the next
        //       request. One bad register must not stop the device for everybody.
        //   after the loop:
        //     - _mailbox.Close() returns the requests nobody has served. Cancel each answer
        //       (TrySetCanceled), so that no caller waits for ever.
        public async Task RunAsync(CancellationToken stop)
        {
            while (true)
            {
                Request request;
                try
                {
                    request = await _mailbox.TakeAsync(stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                try
                {
                    var result = await request.Action(_device, stop).ConfigureAwait(false);
                    request.Answer.TrySetResult(result);
                }
                catch (Exception error)
                {
                    request.Answer.TrySetException(error);
                }
            }

            foreach (var left in _mailbox.Close())
            {
                left.Answer.TrySetCanceled();
            }
        }
    }
}
