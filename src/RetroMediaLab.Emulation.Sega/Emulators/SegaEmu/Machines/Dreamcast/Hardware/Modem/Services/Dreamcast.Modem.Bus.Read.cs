using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    public uint Read(uint address, uint size)
    {
        int register = (int)((address & AddressMask) >> RegisterShift);
        if (register < RegisterBase)
            return ModemId[register & 1];
        register -= RegisterBase;
        if (register < RegisterCount)
            return _bridge.ReadRegister((byte)register);
        if (register != ResetRegister)
            return 0;
        _chip.RefreshStatus();
        return _chip.OperatingState is R6785OperatingState.Normal or R6785OperatingState.ControllerTest or R6785OperatingState.DspTest or R6785OperatingState.EndDsp ? _resetRegister : 0u;
    }
}
