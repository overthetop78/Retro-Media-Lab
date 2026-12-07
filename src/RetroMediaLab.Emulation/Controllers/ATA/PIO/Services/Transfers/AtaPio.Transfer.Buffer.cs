using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void SendBuffer(int length, bool dataOnly)
    {
        _dataOnly = dataOnly;
        _offset = 0;
        _length = length;
        _phase = AtaPhase.Sending;
        Current.Error = _transferError;
        Current.Status = (byte)(C.IdleStatus | C.DataRequest | (_transferError != 0 ? C.Error : 0));
        Current.Interrupt = true;
        UpdateInterrupt();
    }

    private void ReceiveBuffer(int length, bool interrupt)
    {
        _offset = 0;
        _length = length;
        _phase = AtaPhase.Receiving;
        Current.Status = C.IdleStatus | C.DataRequest;
        if (interrupt) Current.Interrupt = true;
        UpdateInterrupt();
    }
}
