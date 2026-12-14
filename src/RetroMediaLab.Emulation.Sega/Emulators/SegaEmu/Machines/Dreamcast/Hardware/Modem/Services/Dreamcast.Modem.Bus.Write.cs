using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    public void Write(uint address, uint data, uint size)
    {
        int register = (int)((address & AddressMask) >> RegisterShift);
        if (register < RegisterBase)
            return;
        register -= RegisterBase;
        if (register < RegisterCount)
            _bridge.WriteRegister((byte)register, (byte)data);
        else if (register == ResetRegister)
            WriteResetRegister(data);
    }
}
