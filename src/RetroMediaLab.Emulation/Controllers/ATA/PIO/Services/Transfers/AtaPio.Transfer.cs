using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void CompleteSector()
    {
        _remaining--;
        Current.Count = (byte)_remaining;
        if (_remaining > 0 && (_phase != AtaPhase.Sending || _transferError == 0)) AdvanceAddress();
    }

    private void Finish(byte error = 0, bool interrupt = true, bool writeFault = false)
    {
        _phase = AtaPhase.Idle;
        _delay = 0;
        Current.Error = error;
        Current.Status = (byte)(C.IdleStatus | (error != 0 ? C.Error : 0) | (writeFault ? C.WriteFault : 0));
        Current.Signals?.SetActivity(false, false);
        if (interrupt) Current.Interrupt = true;
        UpdateInterrupt();
    }

    public bool Busy => (Current.Status & C.Busy) != 0;

    public bool Drq => (Current.Status & C.DataRequest) != 0;
}
