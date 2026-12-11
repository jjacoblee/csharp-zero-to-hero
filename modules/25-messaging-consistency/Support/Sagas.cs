using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace M25.Messaging.Support
{
    /// <summary>One step of a saga: something to do, and how to undo it afterwards.</summary>
    public interface ISagaStep
    {
        string Name { get; }

        Task ExecuteAsync();

        /// <summary>Undoes a step that completed. Must be safe to call more than once.</summary>
        Task CompensateAsync();
    }

    public sealed class SagaResult
    {
        public SagaResult(bool succeeded, string failedStep, Exception error, IReadOnlyList<string> compensated, IReadOnlyList<string> compensationFailures)
        {
            Succeeded = succeeded;
            FailedStep = failedStep;
            Error = error;
            Compensated = compensated;
            CompensationFailures = compensationFailures;
        }

        public bool Succeeded { get; }

        /// <summary>The name of the step that threw, or null when all steps succeeded.</summary>
        public string FailedStep { get; }

        public Exception Error { get; }

        /// <summary>Names of the steps that were undone, in the order in which they were undone.</summary>
        public IReadOnlyList<string> Compensated { get; }

        /// <summary>Names of the steps whose compensation itself failed. These need a human.</summary>
        public IReadOnlyList<string> CompensationFailures { get; }
    }
}
