
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void AdvanceRhythmNoise(State chip)
        {
            unchecked
            {
                byte nbit = default;
                nbit = unchecked((byte)(((chip.rm_noise ^ (chip.rm_noise >> RhythmNoiseFeedbackTap)) & 1u)));
                nbit |= unchecked((byte)((((chip.rm_noise == 0u) ? (int)1 : (int)0) | ((unchecked((int)(chip.testmode)) >> 1) & 1))));
                chip.rm_noise = (unchecked((uint)((unchecked((int)(nbit)) << (RhythmNoiseRegisterBits - 1)))) | (chip.rm_noise >> 1));
            }
        }
    }
}
