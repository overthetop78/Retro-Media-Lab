namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class LightPhaser
{
    private const byte Th = 0x40;
    private const byte TriggerMask = 0x10;
    private const byte DataMask = 0x7f;
    private const int VerticalTolerance = 5;
    private const int HorizontalTolerance = 60;
}
