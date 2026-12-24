
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    public void Reset()
    {
        unchecked
        {
            int i = default;
            _state.OPN.eg_timer = unchecked((uint)(0));
            _state.OPN.eg_cnt = unchecked((uint)(0));
            _state.OPN.lfo_timer_overflow = unchecked((uint)(0));
            _state.OPN.lfo_timer = unchecked((uint)(0));
            _state.OPN.lfo_cnt = unchecked((byte)(0));
            _state.OPN.LFO_AM = LfoAmplitudeMaximum;
            _state.OPN.LFO_PM = unchecked((uint)(0));
            _state.OPN.Control.TAC = 0;
            _state.OPN.Control.TBC = 0;
            _state.OPN.SL3.key_csm = unchecked((byte)(0));
            _state.dacen = unchecked((byte)(0));
            _state.dacout = 0;
            WriteTimerControl(TimerStatusResetMask);
            _state.OPN.Control.TB = 0;
            _state.OPN.Control.TBL = TimerBMaximumPeriod;
            _state.OPN.Control.TA = 0;
            _state.OPN.Control.TAL = TimerAMaximumPeriod;
            ChannelState[] channels = _state.CH;
            int c = default;
            int s = default;
            for (c = 0; (c < ChannelCount); c++)
            {
                channels[(int)(c)].mem_value = 0;
                channels[(int)(c)].FeedbackHistory[(int)(0)] = 0;
                channels[(int)(c)].FeedbackHistory[(int)(1)] = 0;
                for (s = 0; (s < OperatorsPerChannel); s++)
                {
                    channels[(int)(c)].Operators[(int)(s)].Incr = InvalidPhaseIncrement;
                    channels[(int)(c)].Operators[(int)(s)].key = unchecked((byte)(0));
                    channels[(int)(c)].Operators[(int)(s)].phase = unchecked((uint)(0));
                    channels[(int)(c)].Operators[(int)(s)].ssgn = unchecked((byte)(0));
                    channels[(int)(c)].Operators[(int)(s)].state = unchecked((byte)(EnvelopePhase.Off));
                    channels[(int)(c)].Operators[(int)(s)].volume = EnvelopeMaximum;
                    channels[(int)(c)].Operators[(int)(s)].vol_out = unchecked((uint)(EnvelopeMaximum));
                }
            }
            for (i = LastPanningRegister; (i >= FirstPanningRegister); i--)
            {
                OPNWriteReg(i, InitialPanningMask);
                OPNWriteReg((i | SecondBankMask), InitialPanningMask);
            }
            for (i = LastFmControlRegister; (i >= FirstOperatorRegister); i--)
            {
                OPNWriteReg(i, 0);
                OPNWriteReg((i | SecondBankMask), 0);
            }
        }
    }
}
