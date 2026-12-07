using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void StartCommand(byte command)
    {
        var image = Current.Image;
        if (image is null && command != (byte)AtaCommand.Diagnostic) return;
        _command = (command & C.CommandGroupMask) switch
        {
            (byte)AtaCommand.Recalibrate => AtaCommand.Recalibrate,
            (byte)AtaCommand.Seek => AtaCommand.Seek,
            _ => (AtaCommand)command
        };
        Current.Interrupt = false;
        Current.Error = _transferError = 0;
        _dataOnly = false;
        _addressWrapped = false;
        _firstWrite = true;
        _remaining = Current.Count == 0 ? C.MaximumSectorCount : Current.Count;
        _offset = _length = _committed = 0;
        Schedule(AtaPhase.Command);
        UpdateInterrupt();
    }
}
