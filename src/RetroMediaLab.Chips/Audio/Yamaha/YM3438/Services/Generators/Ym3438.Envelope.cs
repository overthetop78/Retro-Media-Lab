
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_EnvelopeADSR(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + EnvelopeAdsrDelay) % OperatorCount);
            byte nkon = chip.eg_kon_latch[(int)(slot)];
            byte okon = chip.eg_kon[(int)(slot)];
            byte kon_event = default;
            byte koff_event = default;
            byte eg_off = default;
            short level = default;
            short nextlevel = unchecked((short)(0));
            short ssg_level = default;
            byte nextstate = chip.eg_state[(int)(slot)];
            short inc = unchecked((short)(0));
            chip.eg_read[(int)(0)] = unchecked((uint)(chip.eg_read_inc));
            chip.eg_read_inc = ((unchecked((int)(chip.eg_inc)) > 0) ? (byte)1 : (byte)0);
            chip.pg_reset[(int)(slot)] = ((((nkon != 0) && (!(okon != 0))) || (chip.eg_ssg_pgrst_latch[(int)(slot)] != 0)) ? (byte)1 : (byte)0);
            kon_event = ((((nkon != 0) && (!(okon != 0))) || ((okon != 0) && (chip.eg_ssg_repeat_latch[(int)(slot)] != 0))) ? (byte)1 : (byte)0);
            koff_event = (((okon != 0) && (!(nkon != 0))) ? (byte)1 : (byte)0);
            ssg_level = (level = unchecked((short)(chip.eg_level[(int)(slot)])));
            if ((chip.eg_ssg_inv[(int)(slot)] != 0))
            {
                ssg_level = unchecked((short)((SsgLevelLimit - unchecked((int)(level)))));
                ssg_level &= unchecked((short)(EnvelopeLevelMask));
            }
            if ((koff_event != 0))
            {
                level = ssg_level;
            }
            if ((chip.eg_ssg_enable[(int)(slot)] != 0))
            {
                eg_off = unchecked((byte)((unchecked((int)(level)) >> SsgLevelShift)));
            }
            else
            {
                eg_off = (((unchecked((int)(level)) & EnvelopeOffMask) == EnvelopeOffMask) ? (byte)1 : (byte)0);
            }
            nextlevel = level;
            if ((kon_event != 0))
            {
                nextstate = unchecked((byte)(EnvelopePhase.Attack));
                if ((chip.eg_ratemax != 0))
                {
                    nextlevel = unchecked((short)(0));
                }
                else if (((((unchecked((int)(chip.eg_state[(int)(slot)])) == (int)EnvelopePhase.Attack) && (unchecked((int)(level)) != 0)) && (chip.eg_inc != 0)) && (nkon != 0)))
                {
                    inc = unchecked((short)((((~unchecked((int)(level))) << unchecked((int)(chip.eg_inc))) >> AttackIncrementShift)));
                }
            }
            else
            {
                switch (chip.eg_state[(int)(slot)])
                {
                    case (byte)EnvelopePhase.Attack:
                        if ((unchecked((int)(level)) == 0))
                        {
                            nextstate = unchecked((byte)(EnvelopePhase.Decay));
                        }
                        else if ((((chip.eg_inc != 0) && (!(chip.eg_ratemax != 0))) && (nkon != 0)))
                        {
                            inc = unchecked((short)((((~unchecked((int)(level))) << unchecked((int)(chip.eg_inc))) >> AttackIncrementShift)));
                        }
                        break;
                    case (byte)EnvelopePhase.Decay:
                        if (((unchecked((int)(level)) >> SustainLevelCompareShift) == (unchecked((int)(chip.eg_sl[(int)(1)])) << SustainRegisterScaleShift)))
                        {
                            nextstate = unchecked((byte)(EnvelopePhase.Sustain));
                        }
                        else if (((!(eg_off != 0)) && (chip.eg_inc != 0)))
                        {
                            inc = unchecked((short)((1 << (unchecked((int)(chip.eg_inc)) - 1))));
                            if ((chip.eg_ssg_enable[(int)(slot)] != 0))
                            {
                                inc <<= SsgIncrementShift;
                            }
                        }
                        break;
                    case (byte)EnvelopePhase.Sustain:
                    case (byte)EnvelopePhase.Release:
                        if (((!(eg_off != 0)) && (chip.eg_inc != 0)))
                        {
                            inc = unchecked((short)((1 << (unchecked((int)(chip.eg_inc)) - 1))));
                            if ((chip.eg_ssg_enable[(int)(slot)] != 0))
                            {
                                inc <<= SsgIncrementShift;
                            }
                        }
                        break;
                    default:
                        break;
                }
                if ((!(nkon != 0)))
                {
                    nextstate = unchecked((byte)(EnvelopePhase.Release));
                }
            }
            if ((chip.eg_kon_csm[(int)(slot)] != 0))
            {
                nextlevel |= unchecked((short)((unchecked((int)(chip.eg_tl[(int)(1)])) << TotalLevelShift)));
            }
            if (((((!(kon_event != 0)) && (!(chip.eg_ssg_hold_up_latch[(int)(slot)] != 0))) && (unchecked((int)(chip.eg_state[(int)(slot)])) != (int)EnvelopePhase.Attack)) && (eg_off != 0)))
            {
                nextstate = unchecked((byte)(EnvelopePhase.Release));
                nextlevel = unchecked((short)(EnvelopeLevelMask));
            }
            nextlevel += inc;
            chip.eg_kon[(int)(slot)] = chip.eg_kon_latch[(int)(slot)];
            chip.eg_level[(int)(slot)] = unchecked((ushort)((unchecked((int)(unchecked((ushort)(nextlevel)))) & EnvelopeLevelMask)));
            chip.eg_state[(int)(slot)] = nextstate;
        }
    }

    private void OPN2_EnvelopePrepare(State chip)
    {
        unchecked
        {
            byte rate = default;
            byte sum = default;
            byte inc = unchecked((byte)(0));
            uint slot = chip.cycles;
            byte rate_sel = default;
            rate = unchecked((byte)(((unchecked((int)(chip.eg_rate)) << 1) + unchecked((int)(chip.eg_ksv)))));
            if ((unchecked((int)(rate)) > EnvelopeRateMaximum))
            {
                rate = unchecked((byte)(EnvelopeRateMaximum));
            }
            sum = unchecked((byte)((((unchecked((int)(rate)) >> EnvelopeRateIndexShift) + unchecked((int)(chip.eg_shift_lock))) & EnvelopeRateSumMask)));
            if (((unchecked((int)(chip.eg_rate)) != 0) && (unchecked((int)(chip.eg_quotient)) == EnvelopeLatchQuotient)))
            {
                if ((unchecked((int)(rate)) < EnvelopeHighRateThreshold))
                {
                    switch (sum)
                    {
                        case EnvelopeUnconditionalStep:
                            inc = unchecked((byte)(1));
                            break;
                        case EnvelopeHighBitStep:
                            inc = unchecked((byte)(((unchecked((int)(rate)) >> 1) & 1)));
                            break;
                        case EnvelopeLowBitStep:
                            inc = unchecked((byte)((unchecked((int)(rate)) & 1)));
                            break;
                        default:
                            break;
                    }
                }
                else
                {
                    int index = ((rate & EnvelopeRateIndexMask) << EnvelopeRateIndexShift) + chip.eg_timer_low_lock;
                    inc = unchecked((byte)(EnvelopeHighRateStepTable[index] + (uint)(rate >> EnvelopeRateIndexShift) - EnvelopeHighRateBias));
                    if ((unchecked((int)(inc)) > EnvelopeMaximumIncrement))
                    {
                        inc = unchecked((byte)(EnvelopeMaximumIncrement));
                    }
                }
            }
            chip.eg_inc = inc;
            chip.eg_ratemax = (((unchecked((int)(rate)) >> 1) == EnvelopeHalfRateMaximum) ? (byte)1 : (byte)0);
            rate_sel = chip.eg_state[(int)(slot)];
            if ((((chip.eg_kon[(int)(slot)] != 0) && (chip.eg_ssg_repeat_latch[(int)(slot)] != 0)) || ((!(chip.eg_kon[(int)(slot)] != 0)) && (chip.eg_kon_latch[(int)(slot)] != 0))))
            {
                rate_sel = unchecked((byte)(EnvelopePhase.Attack));
            }
            switch (rate_sel)
            {
                case (byte)EnvelopePhase.Attack:
                    chip.eg_rate = chip.ar[(int)(slot)];
                    break;
                case (byte)EnvelopePhase.Decay:
                    chip.eg_rate = chip.dr[(int)(slot)];
                    break;
                case (byte)EnvelopePhase.Sustain:
                    chip.eg_rate = chip.sr[(int)(slot)];
                    break;
                case (byte)EnvelopePhase.Release:
                    chip.eg_rate = unchecked((byte)(((unchecked((int)(chip.rr[(int)(slot)])) << 1) | 1)));
                    break;
                default:
                    break;
            }
            chip.eg_ksv = unchecked((byte)((unchecked((int)(chip.pg_kcode)) >> (unchecked((int)(chip.ks[(int)(slot)])) ^ KeyScaleShiftMask))));
            if ((chip.am[(int)(slot)] != 0))
            {
                chip.eg_lfo_am = unchecked((byte)((unchecked((int)(chip.lfo_am)) >> unchecked((int)(EnvelopeAmplitudeShiftTable[(int)(chip.ams[(int)(chip.channel)])])))));
            }
            else
            {
                chip.eg_lfo_am = unchecked((byte)(0));
            }
            chip.eg_tl[(int)(1)] = chip.eg_tl[(int)(0)];
            chip.eg_tl[(int)(0)] = chip.tl[(int)(slot)];
            chip.eg_sl[(int)(1)] = chip.eg_sl[(int)(0)];
            chip.eg_sl[(int)(0)] = chip.sl[(int)(slot)];
        }
    }

    private void OPN2_EnvelopeGenerate(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + EnvelopeOutputDelay) % OperatorCount);
            ushort level = default;
            level = chip.eg_level[(int)(slot)];
            if ((chip.eg_ssg_inv[(int)(slot)] != 0))
            {
                level = unchecked((ushort)((SsgLevelLimit - unchecked((int)(level)))));
            }
            if ((chip.mode_test_21[EnvelopeTimerTestBit] != 0))
            {
                level = unchecked((ushort)(0));
            }
            level &= unchecked((ushort)(EnvelopeLevelMask));
            level += unchecked((ushort)(chip.eg_lfo_am));
            if ((!((chip.mode_csm != 0) && (chip.channel == CsmOutputChannelIndex))))
            {
                level += unchecked((ushort)((unchecked((int)(chip.eg_tl[(int)(0)])) << TotalLevelShift)));
            }
            if ((unchecked((int)(level)) > EnvelopeLevelMask))
            {
                level = unchecked((ushort)(EnvelopeLevelMask));
            }
            chip.eg_out[(int)(slot)] = level;
        }
    }

    private void OPN2_KeyOn(State chip)
    {
        unchecked
        {
            uint slot = chip.cycles;
            uint chan = chip.channel;
            chip.eg_kon_latch[(int)(slot)] = chip.mode_kon[(int)(slot)];
            chip.eg_kon_csm[(int)(slot)] = unchecked((byte)(0));
            if (((chip.channel == CsmChannelIndex) && (chip.mode_kon_csm != 0)))
            {
                chip.eg_kon_latch[(int)(slot)] = unchecked((byte)(1));
                chip.eg_kon_csm[(int)(slot)] = unchecked((byte)(1));
            }
            if ((chip.cycles == unchecked((uint)(chip.mode_kon_channel))))
            {
                chip.mode_kon[(int)(chan)] = chip.mode_kon_operator[(int)(0)];
                chip.mode_kon[(int)((chan + SecondOperatorKeyOffset))] = chip.mode_kon_operator[(int)(1)];
                chip.mode_kon[(int)((chan + ThirdOperatorKeyOffset))] = chip.mode_kon_operator[(int)(2)];
                chip.mode_kon[(int)((chan + FourthOperatorKeyOffset))] = chip.mode_kon_operator[(int)(3)];
            }
        }
    }
}
