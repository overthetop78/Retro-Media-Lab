namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private sealed class OpnState
    {
        public readonly ControlState Control = new();
        public readonly SpecialChannelState SL3 = new();
        public readonly uint[] pan = new uint[PanningEntryCount];
        public uint eg_cnt;
        public uint eg_timer;
        public byte lfo_cnt;
        public uint lfo_timer;
        public uint lfo_timer_overflow;
        public uint LFO_AM;
        public uint LFO_PM;
    }
}
