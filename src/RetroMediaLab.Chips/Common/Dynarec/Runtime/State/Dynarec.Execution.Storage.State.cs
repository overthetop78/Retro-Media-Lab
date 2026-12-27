namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ExecutionStorage
    {
        private readonly int _ownerThread;
        private nint _spills;
        private nuint _spillBytes;
        private FaultSink? _fault;
        private ulong _epoch;
        private bool _active;
    }
}
