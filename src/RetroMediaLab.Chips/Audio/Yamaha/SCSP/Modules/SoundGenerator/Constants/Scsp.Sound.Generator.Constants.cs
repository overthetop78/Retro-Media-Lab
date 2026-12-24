namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int SoundMasterVolumeMask = 0xF;
    private const int SoundMasterVolumeGainBits = 8;
    private const int SoundSlotRegisterAddressBits = 5;
    private const uint SoundSlotRegisterBytes = 1u << SoundSlotRegisterAddressBits;
    private const int SoundSlotCount = 32;
    private const int SoundSlotMask = SoundSlotCount - 1;
    private const int SoundStackCount = SoundSlotCount * 2;
}
