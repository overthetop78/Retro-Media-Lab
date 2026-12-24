namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private sealed class SpecialChannelState
    {
        public readonly uint[] fc = new uint[SpecialFrequencyCount];
        public byte fn_h;
        public readonly byte[] kcode = new byte[SpecialFrequencyCount];
        public readonly uint[] block_fnum = new uint[SpecialFrequencyCount];
        public byte key_csm;
    }
}
