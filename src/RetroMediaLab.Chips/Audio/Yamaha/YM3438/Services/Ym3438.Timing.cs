
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public void Clock(Span<short> stereo)
    {
        if (stereo.Length < OutputChannelCount)
            throw new ArgumentException(null, nameof(stereo));
        int channel = OutputChannelOrder[(int)_state.cycles / OutputTicksPerChannel];
        OPN2_Clock(_state, stereo);
        int volume = _channelVolumes[channel];
        if (volume != ChannelVolumeUnit)
        {
            stereo[0] = (short)(stereo[0] * volume / ChannelVolumeUnit);
            stereo[1] = (short)(stereo[1] * volume / ChannelVolumeUnit);
        }
    }

    private void OPN2_Clock(State chip, Span<short> buffer)
    {
        unchecked
        {
            uint slot = chip.cycles;
            int nextChannel = (int)((chip.channel + 1) % ChannelCount);
            chip.lfo_inc = chip.mode_test_21[LfoIncrementTestBit];
            chip.pg_read >>= 1;
            chip.eg_read[(int)(1)] >>= 1;
            chip.eg_cycle++;
            if (((chip.cycles == EnvelopeAdvanceCycle) && (unchecked((int)(chip.eg_quotient)) == EnvelopeLatchQuotient)))
            {
                if ((chip.eg_cycle_stop != 0))
                {
                    chip.eg_shift_lock = unchecked((byte)(0));
                }
                else
                {
                    chip.eg_shift_lock = unchecked((byte)((unchecked((int)(chip.eg_shift)) + 1)));
                }
                chip.eg_timer_low_lock = unchecked((byte)((unchecked((int)(chip.eg_timer)) & EnvelopeLowCounterMask)));
            }
            switch (chip.cycles)
            {
                case LfoOutputCycle:
                    chip.lfo_pm = unchecked((byte)((unchecked((int)(chip.lfo_cnt)) >> LfoPhaseShift)));
                    if (((unchecked((int)(chip.lfo_cnt)) & LfoHalfCycleMask) != 0))
                    {
                        chip.lfo_am = unchecked((byte)((unchecked((int)(chip.lfo_cnt)) & LfoTriangleMask)));
                    }
                    else
                    {
                        chip.lfo_am = unchecked((byte)((unchecked((int)(chip.lfo_cnt)) ^ LfoTriangleMask)));
                    }
                    chip.lfo_am <<= LfoAmplitudeShift;
                    break;
                case EnvelopeAdvanceCycle:
                    chip.eg_quotient++;
                    chip.eg_quotient %= unchecked((ushort)(EnvelopeTickPeriod));
                    chip.eg_cycle = unchecked((byte)(0));
                    chip.eg_cycle_stop = unchecked((byte)(1));
                    chip.eg_shift = unchecked((byte)(0));
                    chip.eg_timer_inc |= unchecked((byte)((unchecked((int)(chip.eg_quotient)) >> 1)));
                    chip.eg_timer = unchecked((ushort)((unchecked((int)(chip.eg_timer)) + unchecked((int)(chip.eg_timer_inc)))));
                    chip.eg_timer_inc = unchecked((byte)((unchecked((int)(chip.eg_timer)) >> EnvelopeCounterBits)));
                    chip.eg_timer &= unchecked((ushort)(EnvelopeCounterMask));
                    break;
                case ReadbackCycle:
                    chip.pg_read = (chip.pg_phase[PhaseReadbackOperator] & PhaseReadbackMask);
                    chip.eg_read[(int)(1)] = unchecked((uint)(chip.eg_out[(int)(0)]));
                    break;
                case EnvelopeSecondAdvanceCycle:
                    chip.eg_cycle = unchecked((byte)(0));
                    chip.eg_cycle_stop = unchecked((byte)(1));
                    chip.eg_shift = unchecked((byte)(0));
                    chip.eg_timer = unchecked((ushort)((unchecked((int)(chip.eg_timer)) + unchecked((int)(chip.eg_timer_inc)))));
                    chip.eg_timer_inc = unchecked((byte)((unchecked((int)(chip.eg_timer)) >> EnvelopeCounterBits)));
                    chip.eg_timer &= unchecked((ushort)(EnvelopeCounterMask));
                    break;
                case FinalPipelineCycle:
                    chip.lfo_inc |= unchecked((byte)(1));
                    break;
            }
            chip.eg_timer &= unchecked((ushort)((~(unchecked((int)(chip.mode_test_21[EnvelopeTimerTestBit])) << unchecked((int)(chip.eg_cycle))))));
            if (((((unchecked((int)(chip.eg_timer)) >> unchecked((int)(chip.eg_cycle))) | (unchecked((int)(chip.pin_test_in)) & unchecked((int)(chip.eg_custom_timer)))) & unchecked((int)(chip.eg_cycle_stop))) != 0))
            {
                chip.eg_shift = chip.eg_cycle;
                chip.eg_cycle_stop = unchecked((byte)(0));
            }
            OPN2_DoIO(chip);
            OPN2_DoTimerA(chip);
            OPN2_DoTimerB(chip);
            OPN2_KeyOn(chip);
            OPN2_ChOutput(chip);
            OPN2_ChGenerate(chip);
            OPN2_FMPrepare(chip);
            OPN2_FMGenerate(chip);
            OPN2_PhaseGenerate(chip);
            OPN2_PhaseCalcIncrement(chip);
            OPN2_EnvelopeADSR(chip);
            OPN2_EnvelopeGenerate(chip);
            OPN2_EnvelopeSSGEG(chip);
            OPN2_EnvelopePrepare(chip);
            if ((chip.mode_ch3 != 0))
            {
                switch (slot)
                {
                    case SpecialFrequency1Cycle:
                        chip.pg_fnum = chip.fnum_3ch[(int)(1)];
                        chip.pg_block = chip.block_3ch[(int)(1)];
                        chip.pg_kcode = chip.kcode_3ch[(int)(1)];
                        break;
                    case SpecialFrequency2Cycle:
                        chip.pg_fnum = chip.fnum_3ch[(int)(0)];
                        chip.pg_block = chip.block_3ch[(int)(0)];
                        chip.pg_kcode = chip.kcode_3ch[(int)(0)];
                        break;
                    case SpecialFrequency3Cycle:
                        chip.pg_fnum = chip.fnum_3ch[(int)(2)];
                        chip.pg_block = chip.block_3ch[(int)(2)];
                        chip.pg_kcode = chip.kcode_3ch[(int)(2)];
                        break;
                    case NormalFrequencyCycle:
                    default:
                        chip.pg_fnum = chip.fnum[nextChannel];
                        chip.pg_block = chip.block[nextChannel];
                        chip.pg_kcode = chip.kcode[nextChannel];
                        break;
                }
            }
            else
            {
                chip.pg_fnum = chip.fnum[nextChannel];
                chip.pg_block = chip.block[nextChannel];
                chip.pg_kcode = chip.kcode[nextChannel];
            }
            OPN2_UpdateLFO(chip);
            OPN2_DoRegWrite(chip);
            chip.cycles = ((chip.cycles + unchecked((uint)(1))) % unchecked((uint)(OperatorCount)));
            chip.channel = (uint)nextChannel;
            buffer[0] = chip.mol;
            buffer[1] = chip.mor;
            if ((chip.status_time != 0)) chip.status_time--;
        }
    }
}
