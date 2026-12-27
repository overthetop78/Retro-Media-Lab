namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private const byte LinearFaderHardwareType = 1;
    private const byte ReversedFaderHardwareType = 2;
    private const int FaderCommandShift = 8;
    private const int DirectFaderShift = 4;
    private const uint FaderInputMaximum = 127;
    private const uint FaderOutputScale = 1024;
    private const uint FaderIgnoredCommandBit = 1;
    private const uint FaderReverseMultiplyLow = 2050;
    private const uint FaderReverseMaskLow = 139536;
    private const uint FaderReverseMultiplyHigh = 32800;
    private const uint FaderReverseMaskHigh = 558144;
    private const uint FaderReverseCollectMultiplier = 65793;
    private const int FaderReverseCollectShift = 16;
}
