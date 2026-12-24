namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    private readonly ushort[] _fifo = new ushort[PwmChannelCount * PwmFifoDepth];
    private readonly int[] _head = new int[PwmChannelCount], _count = new int[PwmChannelCount], _sample = new int[PwmChannelCount];
    private ushort _control, _cycle;
    private long _nextTick, _lastTime;
    private readonly ushort[] _writeLatch = new ushort[PwmPulseRegisterCount];
    private int _periods, _lastLeft, _lastRight;
    private bool _dmaRequest, _updating;
    // Execution control only: never serialized as guest hardware state.
    private uint _stateRevision;
}
