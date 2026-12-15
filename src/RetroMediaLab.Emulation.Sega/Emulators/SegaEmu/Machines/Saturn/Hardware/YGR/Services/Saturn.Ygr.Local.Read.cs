using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus
{
    public byte Sh1ReadByte(uint address)
    {
        Debug.Assert(false);
        return 0;
    }

    public ushort Sh1ReadWord(uint address)
    {
        if ((address & MpegAddressMask) == MpegAddressBase)
            return readMpegWord(address);

        return chip.LocalReadWord(address & LocalRegisterMask);
    }

    public uint Sh1ReadLong(uint address) => 0;
}
