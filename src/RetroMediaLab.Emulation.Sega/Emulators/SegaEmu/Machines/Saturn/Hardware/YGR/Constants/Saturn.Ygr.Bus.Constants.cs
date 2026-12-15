namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;

public sealed partial class SaturnYgrBus
{
    private const uint HostWindowMask = 0x7FFF;
    private const uint HostWindowEnd = 0x0FFF;
    private const uint HostRegisterMask = 0x3F;

    private const uint LocalRegisterMask = 0xFFFF;
    private const uint MpegAddressMask = 0xF00000;
    private const uint MpegAddressBase = 0x100000;

    internal const int CommandInterruptVector = 70;
    internal const int CdInterruptVector = 71;

    internal const int InterruptPriorityMask = 0x0F;
    internal const int CommandInterruptPriorityShift = 4;
}
