namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Gamepad
{
    internal const byte Th = 0x40;
    private const uint DataMask = 0x3f;
    private const uint ActionMask = 0x30;
    private const uint DirectionMask = 0x03;
    private const uint ExtendedMask = 0x0f;
    private const uint ForcedLowMask = 0x0c;
    private const byte MaximumCounter = 8;
    private const byte CounterIncrement = 2;
    private const byte TimeoutLimit = 25;
    private const uint ReleaseLatency = 172;
}
