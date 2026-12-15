namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus
{
    public bool CheckABusWait(uint address, int size)
    {
        if ((address & HostWindowMask) > HostWindowEnd)
            return false;

        return chip.CheckFifoWait(address & HostRegisterMask, size);
    }
}
