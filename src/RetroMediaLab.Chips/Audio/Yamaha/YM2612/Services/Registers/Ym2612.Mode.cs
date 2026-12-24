
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void OPNWriteMode(int r, int v)
    {
        unchecked
        {
            byte c = default;
            ChannelState CH;
            switch (r)
            {
                case TestRegister:
                    break;
                case LfoRegister:
                    if (((v & LfoEnableMask) != 0))
                    {
                        _state.OPN.lfo_timer_overflow = LfoSamplesPerStepTable[(int)((v & LfoSpeedMask))];
                    }
                    else
                    {
                        _state.OPN.lfo_timer_overflow = unchecked((uint)(0));
                        _state.OPN.lfo_timer = unchecked((uint)(0));
                        _state.OPN.lfo_cnt = unchecked((byte)(0));
                        _state.OPN.LFO_PM = unchecked((uint)(0));
                        _state.OPN.LFO_AM = LfoAmplitudeMaximum;
                    }
                    break;
                case TimerAHighRegister:
                    _state.OPN.Control.TA = ((_state.OPN.Control.TA & TimerALowFieldMask) | (v << TimerAHighShift));
                    _state.OPN.Control.TAL = (TimerAMaximumPeriod - _state.OPN.Control.TA);
                    break;
                case TimerALowRegister:
                    _state.OPN.Control.TA = ((_state.OPN.Control.TA & TimerAHighFieldMask) | (v & ChannelWithinBankMask));
                    _state.OPN.Control.TAL = (TimerAMaximumPeriod - _state.OPN.Control.TA);
                    break;
                case TimerBRegister:
                    _state.OPN.Control.TB = v;
                    _state.OPN.Control.TBL = ((TimerBRegisterRange - v) << TimerBPeriodShift);
                    break;
                case TimerControlRegister:
                    WriteTimerControl(v);
                    break;
                case KeyControlRegister:
                    c = unchecked((byte)((v & ChannelWithinBankMask)));
                    if ((unchecked((int)(c)) == UnusedChannelCode)) break;
                    if (((v & KeySecondBankMask) != 0)) c += ChannelsPerBank;
                    CH = _state.CH[(int)(c)];
                    if (((v & KeyOperator1Mask) != 0)) KeyOn(CH, 0); else KeyOff(CH, 0);
                    if (((v & KeyOperator2Mask) != 0)) KeyOn(CH, 2); else KeyOff(CH, 2);
                    if (((v & KeyOperator3Mask) != 0)) KeyOn(CH, 1); else KeyOff(CH, 1);
                    if (((v & KeyOperator4Mask) != 0)) KeyOn(CH, 3); else KeyOff(CH, 3);
                    break;
            }
        }
    }
}
