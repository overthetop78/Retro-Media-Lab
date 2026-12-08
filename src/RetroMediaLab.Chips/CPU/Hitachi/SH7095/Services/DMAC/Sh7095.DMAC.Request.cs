using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly bool[] _dreq = new bool[C.DreqChannelCount];

    public ReadOnlySpan<bool> Dreq => _dreq;

    public void SetDreq(int channel, bool asserted)
    {
        if (_dreq[channel] == asserted) return;
        SynchronizePeripherals(); _dreq[channel] = asserted; SchedulePeripheralEvent();
    }
    private bool RequestedDma(int channel) => (_io[0x71 + channel] & 3) switch
    {
        0 => _dreq[channel], 1 => SerialReceiveDmaRequest, 2 => SerialTransmitDmaRequest, _ => false
    };

}
