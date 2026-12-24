
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void CalculateOperatorOutput(State chip)
        {
            unchecked
            {
                byte ismod1 = default;
                byte ismod2 = default;
                byte ismod3 = default;
                uint op_mod = default;
                ushort exp_shift = default;
                short output = default;
                uint level = default;
                uint phase = default;
                short routput = default;
                if ((((unchecked((int)(chip.rm_enable)) & RhythmEnableMask) != 0) && ((chip.cycles == 15u) || (chip.cycles == 16u))))
                {
                    ismod1 = 0;
                }
                else
                {
                    ismod1 = unchecked((byte)((((chip.cycles + 1u) / 3u) & 1u)));
                }
                if ((((unchecked((int)(chip.rm_enable)) & DelayedRhythmEnableMask) != 0) && ((chip.cycles == 13u) || (chip.cycles == 14u))))
                {
                    ismod2 = 0;
                }
                else
                {
                    ismod2 = unchecked((byte)((((chip.cycles + 3u) / 3u) & 1u)));
                }
                if ((((unchecked((int)(chip.rm_enable)) & DelayedRhythmEnableMask) != 0) && ((chip.cycles == 16u) || (chip.cycles == 17u))))
                {
                    ismod3 = 0;
                }
                else
                {
                    ismod3 = unchecked((byte)(((chip.cycles / 3u) & 1u)));
                }
                op_mod = 0u;
                if ((ismod3 != 0))
                {
                    op_mod |= unchecked((uint)((unchecked((int)(chip.op_mod)) << 1)));
                }
                if (((ismod2 != 0) && (chip.c_fb != 0)))
                {
                    op_mod |= unchecked((uint)((unchecked((int)(chip.op_fbsum)) >> (FeedbackLevelMask - unchecked((int)(chip.c_fb))))));
                }
                exp_shift = chip.op_exp_s;
                if (((chip.eg_silent != 0) || (((unchecked((int)(chip.op_neg)) & 2) != 0) && (((ismod1 != 0) ? (unchecked((int)(chip.c_dm)) & 4) : (unchecked((int)(chip.c_dc)) & 4)) != 0))))
                {
                    exp_shift |= 12;
                }
                output = unchecked((short)((unchecked((int)(chip.op_exp_m)) >> unchecked((int)(exp_shift)))));
                if (((!(chip.eg_silent != 0)) && ((unchecked((int)(chip.op_neg)) & 2) != 0)))
                {
                    output = unchecked((short)((~unchecked((int)(output)))));
                }
                level = unchecked((uint)((unchecked((int)(chip.op_logsin)) + (unchecked((int)(chip.eg_out)) << 4))));
                if ((level > OperatorLogarithmMaximum))
                {
                    level = OperatorLogarithmMaximum;
                }
                chip.op_exp_m = ExponentialTable[(int)((level & OperatorTableMask))];
                chip.op_exp_s = unchecked((ushort)((level >> 8)));
                phase = ((op_mod + unchecked((uint)(chip.pg_out))) & WaveformPhaseMask);
                if (((phase & WaveformMirrorBit) != 0))
                {
                    phase ^= OperatorTableMask;
                }
                chip.op_logsin = LogSineTable[(int)((phase & OperatorTableMask))];
                chip.op_neg <<= 1;
                chip.op_neg |= unchecked((byte)((phase >> 9)));
                int feedbackIndex = (int)((chip.cycles + 3) % FmChannelCount);
                chip.op_fbsum = (short)(
                    (chip.op_fb1[feedbackIndex] + chip.op_fb2[feedbackIndex]) >> 1);
                if (ismod1 != 0)
                {
                    int index = (int)(chip.cycles % FmChannelCount);
                    chip.op_fb2[index] = chip.op_fb1[index];
                    chip.op_fb1[index] = output;
                }
                chip.op_mod = unchecked((short)((unchecked((int)(output)) & OperatorModulationMask)));
                if ((chip.chip_type == Ds1001))
                {
                    routput = unchecked((short)(0));
                }
                else
                {
                    switch (chip.cycles)
                    {
                        case 2:
                            routput = chip.ch_out_hh;
                            break;
                        case 3:
                            routput = chip.ch_out_tm;
                            break;
                        case 4:
                            routput = chip.ch_out_bd;
                            break;
                        case 8:
                            routput = chip.ch_out_sd;
                            break;
                        case 9:
                            routput = chip.ch_out_tc;
                            break;
                        default:
                            routput = unchecked((short)(0));
                            break;
                    }
                    switch (chip.cycles)
                    {
                        case 15:
                            chip.ch_out_hh = unchecked((short)((unchecked((int)(output)) >> 3)));
                            break;
                        case 16:
                            chip.ch_out_tm = unchecked((short)((unchecked((int)(output)) >> 3)));
                            break;
                        case 17:
                            chip.ch_out_bd = unchecked((short)((unchecked((int)(output)) >> 3)));
                            break;
                        case 0:
                            chip.ch_out_sd = unchecked((short)((unchecked((int)(output)) >> 3)));
                            break;
                        case 1:
                            chip.ch_out_tc = unchecked((short)((unchecked((int)(output)) >> 3)));
                            break;
                        default:
                            break;
                    }
                }
                if ((!((unchecked((int)(chip.rm_enable)) & RhythmEnableMask) != 0))) routput = unchecked((short)(0));
                chip.ch_out = unchecked((short)(((ismod1 != 0) ? unchecked((int)(routput)) : (unchecked((int)(output)) >> 3))));
                // The output pipeline is seven channel slots behind the register scan.
                int outputChannel = ismod1 == 0 ? (int)((chip.cycles + OperatorOutputChannelDelay) % FmChannelCount) : chip.cycles switch
                {
                    2 or 8 => 7,
                    3 or 9 => 8,
                    _ => 6
                };
                chip.ch_out = (short)(chip.ch_out * _channelVolumes[outputChannel] / ChannelVolumeUnit);
            }
        }
    }
}
