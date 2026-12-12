namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Activator
{
    private const byte Th = 0x40;
    private const byte ClockBit = 1;
    private const byte SensorMask = 0x3c;
    private const byte MaximumCounter = 4;
    private const byte InitialResponse = 4;
}
