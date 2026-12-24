
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void update_phase_lfo_slot(OperatorState SLOT, uint pm, byte kc, uint fc)
    {
        unchecked
        {
            int lfo_fn_offset = LfoPhaseTable[(int)((((fc & PhaseModulationFrequencyMask) << PhaseModulationFrequencyShift) + pm))];
            if ((lfo_fn_offset != 0))
            {
                byte blk = unchecked((byte)((fc >> FrequencyBlockShift)));
                fc = (((fc << 1) + unchecked((uint)(lfo_fn_offset))) & DoubledFrequencyMask);
                fc = ((((fc << unchecked((int)(blk))) >> PhaseFrequencyScaleShift) + unchecked((uint)(DetuneTable[(SLOT.DetuneIndex << DetuneKeyCodeShift) + (int)kc]))) & PhaseIncrementMask);
                SLOT.phase += ((fc * SLOT.mul) >> 1);
            }
            else
            {
                SLOT.phase += unchecked((uint)(SLOT.Incr));
            }
        }
    }
    private void update_phase_lfo_channel(ChannelState CH)
    {
        unchecked
        {
            uint fc = CH.block_fnum;
            int lfo_fn_offset = LfoPhaseTable[(int)(((((fc & PhaseModulationFrequencyMask) << PhaseModulationFrequencyShift) + unchecked((uint)(CH.pms))) + _state.OPN.LFO_PM))];
            if ((lfo_fn_offset != 0))
            {
                uint finc = default;
                byte blk = unchecked((byte)((fc >> FrequencyBlockShift)));
                byte kc = CH.kcode;
                fc = (((fc << 1) + unchecked((uint)(lfo_fn_offset))) & DoubledFrequencyMask);
                fc = ((fc << unchecked((int)(blk))) >> PhaseFrequencyScaleShift);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.Operators[(int)(0)].DetuneIndex << DetuneKeyCodeShift) + (int)kc]))) & PhaseIncrementMask);
                CH.Operators[(int)(0)].phase += ((finc * CH.Operators[(int)(0)].mul) >> 1);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.Operators[(int)(2)].DetuneIndex << DetuneKeyCodeShift) + (int)kc]))) & PhaseIncrementMask);
                CH.Operators[(int)(2)].phase += ((finc * CH.Operators[(int)(2)].mul) >> 1);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.Operators[(int)(1)].DetuneIndex << DetuneKeyCodeShift) + (int)kc]))) & PhaseIncrementMask);
                CH.Operators[(int)(1)].phase += ((finc * CH.Operators[(int)(1)].mul) >> 1);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.Operators[(int)(3)].DetuneIndex << DetuneKeyCodeShift) + (int)kc]))) & PhaseIncrementMask);
                CH.Operators[(int)(3)].phase += ((finc * CH.Operators[(int)(3)].mul) >> 1);
            }
            else
            {
                CH.Operators[(int)(0)].phase += unchecked((uint)(CH.Operators[(int)(0)].Incr));
                CH.Operators[(int)(2)].phase += unchecked((uint)(CH.Operators[(int)(2)].Incr));
                CH.Operators[(int)(1)].phase += unchecked((uint)(CH.Operators[(int)(1)].Incr));
                CH.Operators[(int)(3)].phase += unchecked((uint)(CH.Operators[(int)(3)].Incr));
            }
        }
    }
}
