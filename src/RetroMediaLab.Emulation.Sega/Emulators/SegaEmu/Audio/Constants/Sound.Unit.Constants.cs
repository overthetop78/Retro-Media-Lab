namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;

internal sealed partial class SoundUnit
{
    private const int Ym2612ClockRatio = 7 * 6;
    private const int OutputContextSignature = 0x31445541;
    private const int OutputContextHeaderSize = 44;
}
