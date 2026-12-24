namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int RegisterValueMask = 0xFF;
        private const int RegisterGroupMask = 0xF0;
        private const int RegisterIndexMask = 0x0F;
        private const int FrequencyHighRegisterGroup = 0x20;
        private const int InstrumentVolumeRegisterGroup = 0x30;
        private const uint MelodyKeySource = 1u;
        private const uint RhythmKeySource = 2u;
        private const int SustainControlMask = 0x20;
        private const int RhythmControlMask = 0x3F;
        private const int RhythmControlRegister = 0x0E;
        private const int FirstChannelRegister = 0x10;
        private const int LastChannelRegister = 0x3F;
    }
}
