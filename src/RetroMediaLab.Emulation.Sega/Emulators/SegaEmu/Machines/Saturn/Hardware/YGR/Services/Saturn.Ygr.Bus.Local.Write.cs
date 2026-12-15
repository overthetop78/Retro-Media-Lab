using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus
{
    public void Sh1WriteByte(uint address, byte value)
    {
        Debug.Assert(false);
    }

    public void Sh1WriteWord(uint address, ushort value)
    {
        if ((address & MpegAddressMask) == MpegAddressBase)
        {
            writeMpegWord(address, value);
            return;
        }

        chip.LocalWriteWord(address & LocalRegisterMask, value);
    }

    public void Sh1WriteLong(uint address, uint value)
    {
    }
}
