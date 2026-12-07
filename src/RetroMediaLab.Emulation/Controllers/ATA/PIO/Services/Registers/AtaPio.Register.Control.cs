using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public byte ReadControl(int register)
    {
        ObserveImageChange();
        if (Current.Image is null) return C.OpenBusByte;
        return register switch
        {
            C.ControlRegister => Current.Status,
            C.AddressRegister => (byte)((_unit == 0 ? C.MasterSelected : C.SlaveSelected)
                | (~(Current.Head << C.HeadAddressShift) & C.HeadAddressMask)
                | (Writing ? C.AddressWriteGate : 0)),
            _ => C.OpenBusByte
        };
    }

    public void WriteControl(int register, byte value)
    {
        if (register != C.ControlRegister) return;
        var wasReset = (_control & C.SoftwareReset) != 0;
        _control = value;
        if ((value & C.SoftwareReset) != 0)
        {
            _phase = AtaPhase.Reset;
            _delay = 0;
            foreach (var drive in _drives)
            {
                drive.Status = C.Busy;
                drive.Interrupt = false;
                drive.Signals?.SetActivity(false, false);
            }
        }
        else if (wasReset) BeginReset(hardware: false);
        UpdateInterrupt();
    }
}
