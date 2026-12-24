namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void AdvanceNoise()
        {
            unchecked
            {
                uint i = default;
                _state.noise_p += _state.noise_f;
                i = (_state.noise_p >> NoiseFractionBits);
                _state.noise_p &= NoiseFractionMask;
                while ((i != 0))
                {
                    if (((_state.noise_rng & 1u) != 0)) _state.noise_rng ^= NoiseFeedbackPolynomial;
                    _state.noise_rng >>= 1;
                    i--;
                }
            }
        }
    }
}
