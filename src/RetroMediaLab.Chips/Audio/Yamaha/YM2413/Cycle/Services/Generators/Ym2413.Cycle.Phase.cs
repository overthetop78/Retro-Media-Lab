using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Cycle
{
    private void OPLL_PhaseGenerate(State chip)
    {
        unchecked
        {
            uint ismod = default;
            uint phase = default;
            byte rm_bit = default;
            ushort pg_out = default;
            chip.pg_phase[(int)(((chip.cycles + unchecked((uint)(17))) % unchecked((uint)(18))))] = (chip.pg_phase_next + chip.pg_inc);
            if ((((unchecked((int)(chip.rm_enable)) & 64) != 0) && ((chip.cycles == unchecked((uint)(13))) || (chip.cycles == unchecked((uint)(14)))))) {
            ismod = unchecked((uint)(0));
            } else {
            ismod = (((chip.cycles + unchecked((uint)(3))) / unchecked((uint)(3))) & unchecked((uint)(1)));
            }
            phase = chip.pg_phase[(int)(chip.cycles)];
            if (((((unchecked((int)(chip.testmode)) & 4) != 0) || ((ismod != 0) && ((chip.eg_dokon & unchecked((uint)(32768))) != 0))) || ((!(ismod != 0)) && ((chip.eg_dokon & unchecked((uint)(1))) != 0)))) {
            chip.pg_phase_next = unchecked((uint)(0));
            } else {
            chip.pg_phase_next = phase;
            }
            if ((chip.cycles == unchecked((uint)(13)))) {
            chip.rm_hh_bit2 = unchecked((byte)(((phase >> (2 + 9)) & unchecked((uint)(1)))));
            chip.rm_hh_bit3 = unchecked((byte)(((phase >> (3 + 9)) & unchecked((uint)(1)))));
            chip.rm_hh_bit7 = unchecked((byte)(((phase >> (7 + 9)) & unchecked((uint)(1)))));
            chip.rm_hh_bit8 = unchecked((byte)(((phase >> (8 + 9)) & unchecked((uint)(1)))));
            } else if (((chip.cycles == unchecked((uint)(17))) && ((unchecked((int)(chip.rm_enable)) & 128) != 0))) {
            chip.rm_tc_bit3 = unchecked((byte)(((phase >> (3 + 9)) & unchecked((uint)(1)))));
            chip.rm_tc_bit5 = unchecked((byte)(((phase >> (5 + 9)) & unchecked((uint)(1)))));
            }
            if (((unchecked((int)(chip.rm_enable)) & 128) != 0)) {
            switch (chip.cycles) {
            case 13:
            rm_bit = unchecked((byte)((((unchecked((int)(chip.rm_hh_bit2)) ^ unchecked((int)(chip.rm_hh_bit7))) | (unchecked((int)(chip.rm_hh_bit3)) ^ unchecked((int)(chip.rm_tc_bit5)))) | (unchecked((int)(chip.rm_tc_bit3)) ^ unchecked((int)(chip.rm_tc_bit5))))));
            pg_out = unchecked((ushort)((unchecked((int)(rm_bit)) << 9)));
            if (((unchecked((uint)(rm_bit)) ^ (chip.rm_noise & unchecked((uint)(1)))) != 0)) {
            pg_out |= unchecked((ushort)(208));
            } else {
            pg_out |= unchecked((ushort)(52));
            }
            break;
            case 16:
            pg_out = unchecked((ushort)((unchecked((uint)((unchecked((int)(chip.rm_hh_bit8)) << 9))) | ((unchecked((uint)(chip.rm_hh_bit8)) ^ (chip.rm_noise & unchecked((uint)(1)))) << 8))));
            break;
            case 17:
            rm_bit = unchecked((byte)((((unchecked((int)(chip.rm_hh_bit2)) ^ unchecked((int)(chip.rm_hh_bit7))) | (unchecked((int)(chip.rm_hh_bit3)) ^ unchecked((int)(chip.rm_tc_bit5)))) | (unchecked((int)(chip.rm_tc_bit3)) ^ unchecked((int)(chip.rm_tc_bit5))))));
            pg_out = unchecked((ushort)(((unchecked((int)(rm_bit)) << 9) | 256)));
            break;
            default:
            pg_out = unchecked((ushort)((phase >> 9)));
            break;
            }
            } else {
            pg_out = unchecked((ushort)((phase >> 9)));
            }
            chip.pg_out = pg_out;
        }
    }
    private void OPLL_PhaseCalcIncrement(State chip)
    {
        unchecked
        {
            uint freq = default;
            ushort block = default;
            freq = unchecked((uint)((unchecked((int)(chip.c_fnum)) << 1)));
            block = chip.c_block;
            if ((chip.c_vib != 0)) {
            switch (chip.lfo_vib_counter) {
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
            chip.pg_inc = ((freq * pg_multi[(int)(chip.c_multi)]) >> 1);
        }
    }
}
}
