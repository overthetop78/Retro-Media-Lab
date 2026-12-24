
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void advance_lfo()
    {
        unchecked
        {
            if ((_state.OPN.lfo_timer_overflow != 0))
            {
                _state.OPN.lfo_timer++;
                if ((_state.OPN.lfo_timer >= _state.OPN.lfo_timer_overflow))
                {
                    _state.OPN.lfo_timer = unchecked((uint)(0));
                    _state.OPN.lfo_cnt = unchecked((byte)(((unchecked((int)(_state.OPN.lfo_cnt)) + 1) & LfoCounterMask)));
                    if ((unchecked((int)(_state.OPN.lfo_cnt)) < LfoHalfCycle)) _state.OPN.LFO_AM = unchecked((uint)(((unchecked((int)(_state.OPN.lfo_cnt)) ^ LfoTriangleMask) << LfoAmplitudeShift))); else _state.OPN.LFO_AM = unchecked((uint)(((unchecked((int)(_state.OPN.lfo_cnt)) & LfoTriangleMask) << LfoAmplitudeShift)));
                    _state.OPN.LFO_PM = unchecked((uint)((unchecked((int)(_state.OPN.lfo_cnt)) >> LfoPhaseStepShift)));
                }
            }
        }
    }
}
