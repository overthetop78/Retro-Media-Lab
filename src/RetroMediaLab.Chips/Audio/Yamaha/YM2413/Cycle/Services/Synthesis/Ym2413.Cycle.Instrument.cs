using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Cycle
{
    private void OPLL_PreparePatch1(State chip)
    {
        unchecked
        {
            byte instr = default;
            uint mcsel = (((chip.cycles + unchecked((uint)(1))) / unchecked((uint)(3))) & unchecked((uint)(1)));
            uint instr_index = unchecked((uint)(0));
            uint ch = ch_offset[(int)(chip.cycles)];
            Patch patch = default;
            instr = chip.inst[(int)(ch)];
            if ((unchecked((int)(instr)) > 0)) {
            instr_index = unchecked((uint)(((0 + unchecked((int)(instr))) - 1)));
            }
            if ((chip.rm_select <= unchecked((uint)(5)))) {
            instr_index = (unchecked((uint)(15)) + chip.rm_select);
            }
            if (((chip.rm_select <= unchecked((uint)(5))) || (unchecked((int)(instr)) > 0))) {
            patch = chip.patchrom[(int)instr_index];
            } else {
            patch = chip.patch;
            }
            if (((chip.rm_select == unchecked((uint)(1))) || (chip.rm_select == unchecked((uint)(2))))) {
            chip.c_tl = unchecked((byte)((unchecked((int)(chip.inst[(int)(ch)])) << 2)));
            } else if ((mcsel == unchecked((uint)(1)))) {
            chip.c_tl = unchecked((byte)((unchecked((int)(chip.vol[(int)(ch)])) << 2)));
            } else {
            chip.c_tl = patch.tl;
            }
            chip.c_adrr[(int)(0)] = patch.ar[(int)(mcsel)];
            chip.c_adrr[(int)(1)] = patch.dr[(int)(mcsel)];
            chip.c_adrr[(int)(2)] = patch.rr[(int)(mcsel)];
            chip.c_et = patch.et[(int)(mcsel)];
            chip.c_ksr = patch.ksr[(int)(mcsel)];
            chip.c_ksl = patch.ksl[(int)(mcsel)];
            chip.c_ksr_freq = unchecked((byte)(((unchecked((int)(chip.block[(int)(ch)])) << 1) | (unchecked((int)(chip.fnum[(int)(ch)])) >> 8))));
            chip.c_ksl_freq = unchecked((byte)((unchecked((int)(chip.fnum[(int)(ch)])) >> 5)));
            chip.c_ksl_block = chip.block[(int)(ch)];
        }
    }
    private void OPLL_PreparePatch2(State chip)
    {
        unchecked
        {
            byte instr = default;
            uint mcsel = (((chip.cycles + unchecked((uint)(1))) / unchecked((uint)(3))) & unchecked((uint)(1)));
            uint instr_index = unchecked((uint)(0));
            Patch patch = default;
            instr = chip.inst[(int)(ch_offset[(int)(chip.cycles)])];
            if ((unchecked((int)(instr)) > 0)) {
            instr_index = unchecked((uint)(((0 + unchecked((int)(instr))) - 1)));
            }
            if ((chip.rm_select <= unchecked((uint)(5)))) {
            instr_index = (unchecked((uint)(15)) + chip.rm_select);
            }
            if (((chip.rm_select <= unchecked((uint)(5))) || (unchecked((int)(instr)) > 0))) {
            patch = chip.patchrom[(int)instr_index];
            } else {
            patch = chip.patch;
            }
            chip.c_fnum = chip.fnum[(int)(ch_offset[(int)(chip.cycles)])];
            chip.c_block = unchecked((ushort)(chip.block[(int)(ch_offset[(int)(chip.cycles)])]));
            chip.c_multi = patch.multi[(int)(mcsel)];
            chip.c_sl = patch.sl[(int)(mcsel)];
            chip.c_fb = patch.fb;
            chip.c_vib = patch.vib[(int)(mcsel)];
            chip.c_am = patch.am[(int)(mcsel)];
            chip.c_dc <<= 1;
            chip.c_dm <<= 1;
            chip.c_dc |= patch.dc;
            chip.c_dm |= patch.dm;
        }
    }
}
}
