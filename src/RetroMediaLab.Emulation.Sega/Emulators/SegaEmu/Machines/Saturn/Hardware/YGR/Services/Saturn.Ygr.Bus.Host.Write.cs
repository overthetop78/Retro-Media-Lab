namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus
{
    public void ABusWriteWord(uint address, ushort value)
    {
        if ((address & HostWindowMask) <= HostWindowEnd)
            chip.HostWriteWord(address & HostRegisterMask, value);
    }

    public void ABusWriteLong(uint address, uint value)
    {
        if ((address & HostWindowMask) <= HostWindowEnd)
            chip.HostWriteLong(address & HostRegisterMask, value);
    }
}
