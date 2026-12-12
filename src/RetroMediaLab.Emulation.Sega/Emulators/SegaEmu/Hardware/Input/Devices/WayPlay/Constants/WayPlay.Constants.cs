namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class WayPlay
{
    private const byte DisabledBit = 4;
    private const byte ControllerMask = 3;
    private const byte SelectionMask = 7;
    private const byte SelectionShift = 4;
    private const byte DisabledResponse = 124;
    private const byte SecondaryResponse = 127;
    private const byte DisconnectedResponse = 127;
}
