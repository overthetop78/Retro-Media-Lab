
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void AdvanceLfo()
        {
            unchecked
            {
                _state.lfo_am_cnt += _state.lfo_am_inc;
                if ((_state.lfo_am_cnt >= LfoAmplitudePeriod)) _state.lfo_am_cnt -= LfoAmplitudePeriod;
                _lfoAmplitude = unchecked((uint)((unchecked((int)(LfoAmplitudeTable[(int)((_state.lfo_am_cnt >> LfoCounterFractionBits))])) >> 1)));
                _state.lfo_pm_cnt += _state.lfo_pm_inc;
                _lfoPhase = unchecked((int)(((_state.lfo_pm_cnt >> LfoCounterFractionBits) & LfoPhaseMask)));
            }
        }
    }
}
