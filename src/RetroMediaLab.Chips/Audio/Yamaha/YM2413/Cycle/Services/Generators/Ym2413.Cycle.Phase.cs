
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void GenerateOperatorPhase(State chip)
        {
            unchecked
            {
                uint ismod = default;
                uint phase = default;
                byte rm_bit = default;
                ushort pg_out = default;
                chip.pg_phase[(int)(((chip.cycles + 17u) % OperatorPhaseCount))] = (chip.pg_phase_next + chip.pg_inc);
                if ((((unchecked((int)(chip.rm_enable)) & DelayedRhythmEnableMask) != 0) && ((chip.cycles == 13u) || (chip.cycles == 14u))))
                {
                    ismod = 0u;
                }
                else
                {
                    ismod = (((chip.cycles + 3u) / 3u) & 1u);
                }
                phase = chip.pg_phase[(int)(chip.cycles)];
                if (((((unchecked((int)(chip.testmode)) & 4) != 0) || ((ismod != 0) && ((chip.eg_dokon & OperatorKeyOnLatchMask) != 0))) || ((!(ismod != 0)) && ((chip.eg_dokon & 1u) != 0))))
                {
                    chip.pg_phase_next = 0u;
                }
                else
                {
                    chip.pg_phase_next = phase;
                }
                if ((chip.cycles == 13u))
                {
                    chip.rm_hh_bit2 = unchecked((byte)(((phase >> (2 + PhaseFractionBits)) & 1u)));
                    chip.rm_hh_bit3 = unchecked((byte)(((phase >> (3 + PhaseFractionBits)) & 1u)));
                    chip.rm_hh_bit7 = unchecked((byte)(((phase >> (7 + PhaseFractionBits)) & 1u)));
                    chip.rm_hh_bit8 = unchecked((byte)(((phase >> (8 + PhaseFractionBits)) & 1u)));
                }
                else if (((chip.cycles == 17u) && ((unchecked((int)(chip.rm_enable)) & RhythmEnableMask) != 0)))
                {
                    chip.rm_tc_bit3 = unchecked((byte)(((phase >> (3 + PhaseFractionBits)) & 1u)));
                    chip.rm_tc_bit5 = unchecked((byte)(((phase >> (5 + PhaseFractionBits)) & 1u)));
                }
                if (((unchecked((int)(chip.rm_enable)) & RhythmEnableMask) != 0))
                {
                    switch (chip.cycles)
                    {
                        case 13:
                            rm_bit = unchecked((byte)((((unchecked((int)(chip.rm_hh_bit2)) ^ unchecked((int)(chip.rm_hh_bit7))) | (unchecked((int)(chip.rm_hh_bit3)) ^ unchecked((int)(chip.rm_tc_bit5)))) | (unchecked((int)(chip.rm_tc_bit3)) ^ unchecked((int)(chip.rm_tc_bit5))))));
                            pg_out = unchecked((ushort)((unchecked((int)(rm_bit)) << 9)));
                            if (((unchecked((uint)(rm_bit)) ^ (chip.rm_noise & 1u)) != 0))
                            {
                                pg_out |= 208;
                            }
                            else
                            {
                                pg_out |= 52;
                            }
                            break;
                        case 16:
                            pg_out = unchecked((ushort)((unchecked((uint)((unchecked((int)(chip.rm_hh_bit8)) << 9))) | ((unchecked((uint)(chip.rm_hh_bit8)) ^ (chip.rm_noise & 1u)) << 8))));
                            break;
                        case 17:
                            rm_bit = unchecked((byte)((((unchecked((int)(chip.rm_hh_bit2)) ^ unchecked((int)(chip.rm_hh_bit7))) | (unchecked((int)(chip.rm_hh_bit3)) ^ unchecked((int)(chip.rm_tc_bit5)))) | (unchecked((int)(chip.rm_tc_bit3)) ^ unchecked((int)(chip.rm_tc_bit5))))));
                            pg_out = unchecked((ushort)(((unchecked((int)(rm_bit)) << 9) | 256)));
                            break;
                        default:
                            pg_out = unchecked((ushort)((phase >> PhaseFractionBits)));
                            break;
                    }
                }
                else
                {
                    pg_out = unchecked((ushort)((phase >> PhaseFractionBits)));
                }
                chip.pg_out = pg_out;
            }
        }
        private void CalculatePhaseIncrement(State chip)
        {
            unchecked
            {
                uint freq = default;
                ushort block = default;
                freq = unchecked((uint)((unchecked((int)(chip.c_fnum)) << 1)));
                block = chip.c_block;
                if ((chip.c_vib != 0))
                {
                    switch (chip.lfo_vib_counter)
                    {
                        case 0:
                        case 4:
                            break;
                        case 1:
                        case 3:
                            freq += (freq >> 8);
                            break;
                        case 2:
                            freq += (freq >> 7);
                            break;
                        case 5:
                        case 7:
                            freq -= (freq >> 8);
                            break;
                        case 6:
                            freq -= (freq >> 7);
                            break;
                    }
                }
                freq = ((freq << unchecked((int)(block))) >> 1);
                chip.pg_inc = ((freq * FrequencyMultiplierTable[(int)(chip.c_multi)]) >> 1);
            }
        }
    }
}
