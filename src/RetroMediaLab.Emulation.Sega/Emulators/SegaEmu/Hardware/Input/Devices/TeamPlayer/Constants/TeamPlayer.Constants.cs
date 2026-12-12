namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class TeamPlayer
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte NibbleMask = 0x0f;
    private const byte ControllerCount = 4;
    private const byte TableSize = 12;
    private const byte DevicePhase = 4;
    private const byte DataPhase = 8;
    private const byte NoDataEntry = byte.MaxValue;
}
