using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly bool[] _dreq = new bool[Sh7095Constants.DreqChannelCount];

    private byte _dreqEdgePending, _dreqEdgeBurst;

    public ReadOnlySpan<bool> Dreq => _dreq;

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void SetDreq(int channel, bool asserted)
    {
        if (_dreq[channel] != asserted) ChangeDreq(channel, asserted);
    }

    private void ChangeDreq(int channel, bool asserted)
    {
        uint generation = _signalGeneration;
        SynchronizePeripherals();
        if (generation != _signalGeneration || _dreq[channel] == asserted) return;
        _dreq[channel] = asserted;
        // This API supplies an already-qualified logical assertion, not an electrical pin level.
        uint control = Io32(0x18c + channel * 16);
        if (asserted && (control & 0x243) == 0x41 && (_io[0x1b3] & 7) == 1 && (_io[0x71 + channel] & 3) == 0)
            _dreqEdgePending |= (byte)(1 << channel);
        SchedulePeripheralEvent();
    }
    private bool RequestedDma(int channel) => (_io[0x71 + channel] & 3) switch
    {
        0 => (_io[0x18f + (channel << 4)] & 0x40) == 0 ? _dreq[channel]
            : ((_dreqEdgePending | _dreqEdgeBurst) & (1 << channel)) != 0,
        1 => SerialReceiveDmaRequest, 2 => SerialTransmitDmaRequest, _ => false
    };

}
