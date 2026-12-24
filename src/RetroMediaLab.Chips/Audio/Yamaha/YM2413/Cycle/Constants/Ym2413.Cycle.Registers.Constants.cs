namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private const int PortPulseHistoryMask = 3;
        private const uint DataPortSelectMask = 1u;
        private const int ModeAddressValidMask = 0x10;
        private const int RegisterIndexMask = 0x0F;
        private const int RegisterGroupMask = 0xF0;
        private const int FmAddressRejectMask = 0xC0;
        private const int FrequencyLowGroup = 0x10;
        private const int FrequencyHighGroup = 0x20;
        private const int InstrumentVolumeGroup = 0x30;
        private const int RhythmControlRegister = 0x0E;
        private const int TestModeRegister = 0x0F;
    }
}
