
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void UpdateEnvelopeKeyScaleAndLevel(State chip)
        {
            unchecked
            {
                int ksl = default;
                ksl = unchecked((int)((EnvelopeKeyScaleTable[(int)(chip.c_ksl_freq)] - unchecked((uint)(((8 - unchecked((int)(chip.c_ksl_block))) << 3))))));
                if ((ksl < 0))
                {
                    ksl = 0;
                }
                ksl <<= 1;
                if ((chip.c_ksl != 0))
                {
                    ksl = (ksl >> (3 - unchecked((int)(chip.c_ksl))));
                }
                else
                {
                    ksl = 0;
                }
                chip.eg_ksltl = unchecked((ushort)((ksl + (unchecked((int)(chip.c_tl)) << 1))));
            }
        }
        private void CalculateEnvelopeOutput(State chip)
        {
            unchecked
            {
                int level = unchecked((int)(chip.eg_level[(int)(((chip.cycles + 17u) % OperatorPhaseCount))]));
                level += unchecked((int)(chip.eg_ksltl));
                if ((chip.c_am != 0))
                {
                    level += unchecked((int)(chip.lfo_am_out));
                }
                if ((level > EnvelopeMaximum))
                {
                    level = EnvelopeMaximum;
                }
                if (((unchecked((int)(chip.testmode)) & 1) != 0))
                {
                    level = 0;
                }
                chip.eg_out = unchecked((byte)(level));
            }
        }
        private void AdvanceEnvelopePhase(State chip)
        {
            unchecked
            {
                byte timer_inc = default;
                byte timer_bit = default;
                byte timer_low = default;
                byte rate = default;
                byte state_rate = default;
                byte ksr = default;
                byte sum = default;
                byte rate_hi = default;
                byte rate_lo = default;
                int level = default;
                int next_level = default;
                byte zero = default;
                byte state = default;
                byte next_state = default;
                int step = default;
                int sl = default;
                uint mcsel = (((chip.cycles + 1u) / 3u) & 1u);
                if (((unchecked((int)(chip.eg_counter_state)) & 3) != 3))
                {
                    timer_inc = 0;
                }
                else if ((chip.cycles == 0u))
                {
                    timer_inc = 1;
                }
                else
                {
                    timer_inc = chip.eg_timer_carry;
                }
                timer_low = unchecked((byte)((chip.eg_timer & 3u)));
                timer_bit = unchecked((byte)((chip.eg_timer & 1u)));
                timer_bit += timer_inc;
                chip.eg_timer_carry = unchecked((byte)((unchecked((int)(timer_bit)) >> 1)));
                chip.eg_timer = (unchecked((uint)(((unchecked((int)(timer_bit)) & 1) << 17))) | (chip.eg_timer >> 1));
                if (((unchecked((int)(chip.testmode)) & 8) != 0))
                {
                    chip.eg_timer &= EnvelopeTestTimerMask;
                    chip.eg_timer |= unchecked((uint)(((unchecked((int)(chip.write_data)) << (16 - 2)) & EnvelopeTestInputBit)));
                }
                if (((!(chip.eg_timer_shift_stop != 0)) && (((chip.eg_timer >> 16) & 1u) != 0)))
                {
                    chip.eg_timer_shift = unchecked((byte)(chip.cycles));
                }
                if (((chip.cycles == 0u) && ((unchecked((int)(chip.eg_counter_state_prev)) & 1) == 1)))
                {
                    chip.eg_timer_low_lock = timer_low;
                    chip.eg_timer_shift_lock = chip.eg_timer_shift;
                    if ((unchecked((int)(chip.eg_timer_shift_lock)) > 13)) chip.eg_timer_shift_lock = 0;
                    chip.eg_timer_shift = 0;
                }
                chip.eg_timer_shift_stop |= unchecked((byte)(((chip.eg_timer >> 16) & 1u)));
                if ((chip.cycles == 0u))
                {
                    chip.eg_timer_shift_stop = 0;
                }
                chip.eg_counter_state_prev = chip.eg_counter_state;
                if ((chip.cycles == 17u))
                {
                    chip.eg_counter_state++;
                }
                level = unchecked((int)(chip.eg_level[(int)(((chip.cycles + 16u) % OperatorPhaseCount))]));
                next_level = level;
                zero = ((level == 0) ? (byte)1 : (byte)0);
                chip.eg_silent = ((level == EnvelopeMaximum) ? (byte)1 : (byte)0);
                if ((((unchecked((int)(chip.eg_state[(int)(((chip.cycles + 16u) % OperatorPhaseCount))])) != (byte)EnvelopePhase.Attack) && ((unchecked((int)(chip.eg_off)) & 2) != 0)) && (!((chip.eg_dokon & 2u) != 0))))
                {
                    next_level = EnvelopeMaximum;
                }
                if (((chip.eg_maxrate != 0) && ((chip.eg_dokon & 2u) != 0)))
                {
                    next_level = 0;
                }
                state = chip.eg_state[(int)(((chip.cycles + 16u) % OperatorPhaseCount))];
                next_state = (byte)EnvelopePhase.Attack;
                step = 0;
                sl = unchecked((int)(chip.eg_sl));
                switch (state)
                {
                    case (byte)EnvelopePhase.Attack:
                        if ((((!(chip.eg_maxrate != 0)) && ((unchecked((int)(chip.eg_kon)) & 2) != 0)) && (!(zero != 0))))
                        {
                            int shift = ((unchecked((int)(chip.eg_rate_hi)) < 12) ? unchecked((int)(chip.eg_inc_lo)) : ((unchecked((int)(chip.eg_rate_hi)) - 11) + unchecked((int)(chip.eg_inc_hi))));
                            if ((shift > 0))
                            {
                                step = ((~level) >> (5 - shift));
                            }
                        }
                        if ((zero != 0))
                        {
                            next_state = (byte)EnvelopePhase.Decay;
                        }
                        else
                        {
                            next_state = (byte)EnvelopePhase.Attack;
                        }
                        break;
                    case (byte)EnvelopePhase.Decay:
                        if ((((!((unchecked((int)(chip.eg_off)) & 2) != 0)) && (!((chip.eg_dokon & 2u) != 0))) && ((level >> 3) != sl)))
                        {
                            byte i0 = (((unchecked((int)(chip.eg_rate_hi)) == 15) || ((unchecked((int)(chip.eg_rate_hi)) == 14) && (chip.eg_inc_hi != 0))) ? (byte)1 : (byte)0);
                            byte i1 = ((((((((unchecked((int)(chip.eg_rate_hi)) == 14) && (!(chip.eg_inc_hi != 0))) || ((unchecked((int)(chip.eg_rate_hi)) == 13) && (chip.eg_inc_hi != 0))) || (((unchecked((int)(chip.eg_rate_hi)) == 13) && (!(chip.eg_inc_hi != 0))) && ((unchecked((int)(chip.eg_counter_state_prev)) & 1) != 0))) || (((unchecked((int)(chip.eg_rate_hi)) == 12) && (chip.eg_inc_hi != 0)) && ((unchecked((int)(chip.eg_counter_state_prev)) & 1) != 0))) || (((unchecked((int)(chip.eg_rate_hi)) == 12) && (!(chip.eg_inc_hi != 0))) && ((unchecked((int)(chip.eg_counter_state_prev)) & 3) == 3))) || ((chip.eg_inc_lo != 0) && ((unchecked((int)(chip.eg_counter_state_prev)) & 3) == 3))) ? (byte)1 : (byte)0);
                            step = ((unchecked((int)(i0)) << 1) | unchecked((int)(i1)));
                        }
                        if (((level >> 3) == sl))
                        {
                            next_state = (byte)EnvelopePhase.Sustain;
                        }
                        else
                        {
                            next_state = (byte)EnvelopePhase.Decay;
                        }
                        break;
                    case (byte)EnvelopePhase.Sustain:
                    case (byte)EnvelopePhase.Release:
                        if (((!((unchecked((int)(chip.eg_off)) & 2) != 0)) && (!((chip.eg_dokon & 2u) != 0))))
                        {
                            byte i0 = (((unchecked((int)(chip.eg_rate_hi)) == 15) || ((unchecked((int)(chip.eg_rate_hi)) == 14) && (chip.eg_inc_hi != 0))) ? (byte)1 : (byte)0);
                            byte i1 = ((((((((unchecked((int)(chip.eg_rate_hi)) == 14) && (!(chip.eg_inc_hi != 0))) || ((unchecked((int)(chip.eg_rate_hi)) == 13) && (chip.eg_inc_hi != 0))) || (((unchecked((int)(chip.eg_rate_hi)) == 13) && (!(chip.eg_inc_hi != 0))) && ((unchecked((int)(chip.eg_counter_state_prev)) & 1) != 0))) || (((unchecked((int)(chip.eg_rate_hi)) == 12) && (chip.eg_inc_hi != 0)) && ((unchecked((int)(chip.eg_counter_state_prev)) & 1) != 0))) || (((unchecked((int)(chip.eg_rate_hi)) == 12) && (!(chip.eg_inc_hi != 0))) && ((unchecked((int)(chip.eg_counter_state_prev)) & 3) == 3))) || ((chip.eg_inc_lo != 0) && ((unchecked((int)(chip.eg_counter_state_prev)) & 3) == 3))) ? (byte)1 : (byte)0);
                            step = ((unchecked((int)(i0)) << 1) | unchecked((int)(i1)));
                        }
                        next_state = state;
                        break;
                }
                if ((!((unchecked((int)(chip.eg_kon)) & 2) != 0)))
                {
                    next_state = (byte)EnvelopePhase.Release;
                }
                if (((chip.eg_dokon & 2u) != 0))
                {
                    next_state = (byte)EnvelopePhase.Attack;
                }
                chip.eg_level[(int)(((chip.cycles + 16u) % OperatorPhaseCount))] = unchecked((byte)((next_level + step)));
                chip.eg_state[(int)(((chip.cycles + 16u) % OperatorPhaseCount))] = next_state;
                rate_hi = unchecked((byte)((unchecked((int)(chip.eg_rate)) >> 2)));
                rate_lo = unchecked((byte)((unchecked((int)(chip.eg_rate)) & 3)));
                chip.eg_inc_hi = unchecked((byte)(EnvelopeStepTable[(int)(rate_lo) * 4 + (int)(chip.eg_timer_low_lock)]));
                sum = unchecked((byte)(((unchecked((int)(chip.eg_timer_shift_lock)) + unchecked((int)(rate_hi))) & 15)));
                chip.eg_inc_lo = 0;
                if (((unchecked((int)(rate_hi)) < 12) && (!(chip.eg_zerorate != 0))))
                {
                    switch (sum)
                    {
                        case 12:
                            chip.eg_inc_lo = 1;
                            break;
                        case 13:
                            chip.eg_inc_lo = unchecked((byte)(((unchecked((int)(rate_lo)) >> 1) & 1)));
                            break;
                        case 14:
                            chip.eg_inc_lo = unchecked((byte)((unchecked((int)(rate_lo)) & 1)));
                            break;
                    }
                }
                chip.eg_maxrate = ((unchecked((int)(rate_hi)) == 15) ? (byte)1 : (byte)0);
                chip.eg_rate_hi = rate_hi;
                chip.eg_kon <<= 1;
                chip.eg_kon |= chip.kon[(int)(ChannelOffsetTable[(int)(chip.cycles)])];
                chip.eg_off <<= 1;
                chip.eg_off |= (((unchecked((int)(chip.eg_level[(int)(chip.cycles)])) >> 2) == 31) ? (byte)1 : (byte)0);
                switch (chip.rm_select)
                {
                    case 0:
                    case 3:
                        chip.eg_kon |= unchecked((byte)(((unchecked((int)(chip.rhythm)) >> 4) & 1)));
                        break;
                    case 4:
                        chip.eg_kon |= unchecked((byte)(((unchecked((int)(chip.rhythm)) >> 3) & 1)));
                        break;
                    case 2:
                        chip.eg_kon |= unchecked((byte)(((unchecked((int)(chip.rhythm)) >> 2) & 1)));
                        break;
                    case 5:
                        chip.eg_kon |= unchecked((byte)(((unchecked((int)(chip.rhythm)) >> 1) & 1)));
                        break;
                    case 1:
                        chip.eg_kon |= unchecked((byte)((unchecked((int)(chip.rhythm)) & 1)));
                        break;
                }
                rate = 0;
                chip.eg_dokon <<= 1;
                state_rate = chip.eg_state[(int)(chip.cycles)];
                if ((((unchecked((int)(state_rate)) == (byte)EnvelopePhase.Release) && ((unchecked((int)(chip.eg_kon)) & 1) != 0)) && ((unchecked((int)(chip.eg_off)) & 1) != 0)))
                {
                    state_rate = (byte)EnvelopePhase.Attack;
                    chip.eg_dokon |= 1u;
                }
                switch (state_rate)
                {
                    case (byte)EnvelopePhase.Attack:
                        rate = chip.c_adrr[0];
                        break;
                    case (byte)EnvelopePhase.Decay:
                        rate = chip.c_adrr[1];
                        break;
                    case (byte)EnvelopePhase.Sustain:
                        if ((!(chip.c_et != 0)))
                        {
                            rate = chip.c_adrr[2];
                        }
                        break;
                    case (byte)EnvelopePhase.Release:
                        if ((chip.son[(int)(ChannelOffsetTable[(int)(chip.cycles)])] != 0))
                        {
                            rate = 5;
                        }
                        else
                        {
                            rate = chip.c_adrr[2];
                        }
                        break;
                }
                if (((((!((unchecked((int)(chip.eg_kon)) & 1) != 0)) && (!(mcsel != 0))) && (chip.rm_select != 2u)) && (chip.rm_select != 1u)))
                {
                    rate = 0;
                }
                if (((((unchecked((int)(chip.eg_kon)) & 1) != 0) && (unchecked((int)(chip.eg_state[(int)(chip.cycles)])) == (byte)EnvelopePhase.Release)) && (!((unchecked((int)(chip.eg_off)) & 1) != 0))))
                {
                    rate = 12;
                }
                if (((((!((unchecked((int)(chip.eg_kon)) & 1) != 0)) && (!(chip.son[(int)(ChannelOffsetTable[(int)(chip.cycles)])] != 0))) && (mcsel == 1u)) && (!(chip.c_et != 0))))
                {
                    rate = 7;
                }
                chip.eg_zerorate = ((unchecked((int)(rate)) == 0) ? (byte)1 : (byte)0);
                ksr = chip.c_ksr_freq;
                if ((!(chip.c_ksr != 0))) ksr >>= 2;
                chip.eg_rate = unchecked((byte)(((unchecked((int)(rate)) << 2) + unchecked((int)(ksr)))));
                if (((unchecked((int)(chip.eg_rate)) & 64) != 0))
                {
                    chip.eg_rate = unchecked((byte)((60 | (unchecked((int)(ksr)) & 3))));
                }
                chip.eg_sl = unchecked((ushort)(chip.c_sl));
            }
        }
    }
}
