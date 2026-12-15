using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus
{
    public ushort ABusReadWord(uint address)
    {
        if ((address & HostWindowMask) <= HostWindowEnd)
            return chip.HostReadWord(address & HostRegisterMask);

        Debug.Assert(false);
        return 0;
    }

    public uint ABusReadLong(uint address)
    {
        if ((address & HostWindowMask) <= HostWindowEnd)
            return chip.HostReadLong(address & HostRegisterMask);

        return 0;
    }
}
