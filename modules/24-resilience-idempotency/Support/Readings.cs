namespace M24.Resilience.Support
{
    /// <summary>
    /// A message from a machine: "my part counter now shows TotalCount". The machine numbers its
    /// messages (Sequence 1, 2, 3 ...). The network delivers them at least once, in any order.
    /// </summary>
    public sealed class CounterReading
    {
        public CounterReading(string machineId, long sequence, long totalCount)
        {
            MachineId = machineId;
            Sequence = sequence;
            TotalCount = totalCount;
        }

        public string MachineId { get; }

        public long Sequence { get; }

        public long TotalCount { get; }
    }
}
