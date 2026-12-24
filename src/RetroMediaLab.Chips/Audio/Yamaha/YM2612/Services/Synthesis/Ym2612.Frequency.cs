
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void refresh_fc_eg_slot(OperatorState SLOT, uint fc, uint kc)
    {
        unchecked
        {
            fc += unchecked((uint)(DetuneTable[(SLOT.DetuneIndex << DetuneKeyCodeShift) + (int)kc]));
            fc &= PhaseIncrementMask;
            SLOT.Incr = unchecked((int)(((fc * SLOT.mul) >> 1)));
            kc = (kc >> unchecked((int)(SLOT.KSR)));
            if ((unchecked((uint)(SLOT.ksr)) != kc))
            {
                SLOT.ksr = unchecked((byte)(kc));
                if (((SLOT.ar + kc) < MaximumEnvelopeRegisterRate))
                {
                    SLOT.eg_sh_ar = EnvelopeRateShiftTable[(int)((SLOT.ar + kc))];
                    SLOT.eg_sel_ar = EnvelopeRateSelectTable[(int)((SLOT.ar + kc))];
                }
                else
                {
                    SLOT.eg_sh_ar = unchecked((byte)(0));
                    SLOT.eg_sel_ar = MaximumEnvelopeStepSelector;
                }
                SLOT.eg_sh_d1r = EnvelopeRateShiftTable[(int)((SLOT.d1r + kc))];
                SLOT.eg_sel_d1r = EnvelopeRateSelectTable[(int)((SLOT.d1r + kc))];
                SLOT.eg_sh_d2r = EnvelopeRateShiftTable[(int)((SLOT.d2r + kc))];
                SLOT.eg_sel_d2r = EnvelopeRateSelectTable[(int)((SLOT.d2r + kc))];
                SLOT.eg_sh_rr = EnvelopeRateShiftTable[(int)((SLOT.rr + kc))];
                SLOT.eg_sel_rr = EnvelopeRateSelectTable[(int)((SLOT.rr + kc))];
            }
        }
    }
    private void refresh_fc_eg_chan(ChannelState CH)
    {
        unchecked
        {
            if ((CH.Operators[(int)(0)].Incr == InvalidPhaseIncrement))
            {
                int fc = unchecked((int)(CH.fc));
                int kc = unchecked((int)(CH.kcode));
                refresh_fc_eg_slot(CH.Operators[(int)(0)], unchecked((uint)(fc)), unchecked((uint)(kc)));
                refresh_fc_eg_slot(CH.Operators[(int)(2)], unchecked((uint)(fc)), unchecked((uint)(kc)));
                refresh_fc_eg_slot(CH.Operators[(int)(1)], unchecked((uint)(fc)), unchecked((uint)(kc)));
                refresh_fc_eg_slot(CH.Operators[(int)(3)], unchecked((uint)(fc)), unchecked((uint)(kc)));
            }
        }
    }
}
