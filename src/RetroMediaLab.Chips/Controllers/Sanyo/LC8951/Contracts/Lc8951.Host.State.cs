namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private HostState? _hostState;

    private sealed class HostState
    {
        public readonly byte[] Commands = new byte[CommandFifoCapacity];
        public readonly byte[] Status = new byte[ExtendedStatusCapacity];
        public int CommandHead, CommandCount, StatusHead, StatusCount;
        public byte Control2, Output = HostUndrivenData;
        public bool StatusTriggered, BufferStopPending;
        public bool EnableHigh = true, ReadHigh = true, WriteHigh = true, DataSelected;
        public bool ReadAccepted, ReadData, LastRead;

        public void Reset()
        {
            Array.Clear(Commands);
            Array.Clear(Status);
            CommandHead = CommandCount = StatusHead = StatusCount = 0;
            Control2 = 0;
            Output = HostUndrivenData;
            StatusTriggered = BufferStopPending = ReadAccepted = ReadData = LastRead = false;
        }
    }
}
