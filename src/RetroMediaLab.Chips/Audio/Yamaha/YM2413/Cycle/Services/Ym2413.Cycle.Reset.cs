
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private static void ClearState(State chip)
        {
            chip.chip_type = 0;
            chip.cycles = 0;
            chip.slot = 0;
            chip.patchrom = [];
            chip.write_data = 0;
            chip.write_a = 0;
            chip.write_d = 0;
            chip.write_a_en = 0;
            chip.write_d_en = 0;
            chip.write_fm_address = 0;
            chip.write_fm_data = 0;
            chip.write_mode_address = 0;
            chip.address = 0;
            chip.data = 0;
            chip.eg_counter_state = 0;
            chip.eg_counter_state_prev = 0;
            chip.eg_timer = 0;
            chip.eg_timer_low_lock = 0;
            chip.eg_timer_carry = 0;
            chip.eg_timer_shift = 0;
            chip.eg_timer_shift_lock = 0;
            chip.eg_timer_shift_stop = 0;
            chip.eg_state.AsSpan().Clear();
            chip.eg_level.AsSpan().Clear();
            chip.eg_kon = 0;
            chip.eg_dokon = 0;
            chip.eg_off = 0;
            chip.eg_rate = 0;
            chip.eg_maxrate = 0;
            chip.eg_zerorate = 0;
            chip.eg_inc_lo = 0;
            chip.eg_inc_hi = 0;
            chip.eg_rate_hi = 0;
            chip.eg_sl = 0;
            chip.eg_ksltl = 0;
            chip.eg_out = 0;
            chip.eg_silent = 0;
            chip.pg_fnum = 0;
            chip.pg_block = 0;
            chip.pg_out = 0;
            chip.pg_inc = 0;
            chip.pg_phase.AsSpan().Clear();
            chip.pg_phase_next = 0;
            chip.op_fb1.AsSpan().Clear();
            chip.op_fb2.AsSpan().Clear();
            chip.op_fbsum = 0;
            chip.op_mod = 0;
            chip.op_neg = 0;
            chip.op_logsin = 0;
            chip.op_exp_m = 0;
            chip.op_exp_s = 0;
            chip.ch_out = 0;
            chip.ch_out_hh = 0;
            chip.ch_out_tm = 0;
            chip.ch_out_bd = 0;
            chip.ch_out_sd = 0;
            chip.ch_out_tc = 0;
            chip.lfo_counter = 0;
            chip.lfo_vib_counter = 0;
            chip.lfo_am_counter = 0;
            chip.lfo_am_step = 0;
            chip.lfo_am_dir = 0;
            chip.lfo_am_car = 0;
            chip.lfo_am_out = 0;
            chip.fnum.AsSpan().Clear();
            chip.block.AsSpan().Clear();
            chip.kon.AsSpan().Clear();
            chip.son.AsSpan().Clear();
            chip.vol.AsSpan().Clear();
            chip.inst.AsSpan().Clear();
            chip.rhythm = 0;
            chip.testmode = 0;
            chip.patch.tl = 0;
            chip.patch.dc = 0;
            chip.patch.dm = 0;
            chip.patch.fb = 0;
            chip.patch.am.AsSpan().Clear();
            chip.patch.vib.AsSpan().Clear();
            chip.patch.et.AsSpan().Clear();
            chip.patch.ksr.AsSpan().Clear();
            chip.patch.multi.AsSpan().Clear();
            chip.patch.ksl.AsSpan().Clear();
            chip.patch.ar.AsSpan().Clear();
            chip.patch.dr.AsSpan().Clear();
            chip.patch.sl.AsSpan().Clear();
            chip.patch.rr.AsSpan().Clear();
            chip.c_instr = 0;
            chip.c_op = 0;
            chip.c_tl = 0;
            chip.c_dc = 0;
            chip.c_dm = 0;
            chip.c_fb = 0;
            chip.c_am = 0;
            chip.c_vib = 0;
            chip.c_et = 0;
            chip.c_ksr = 0;
            chip.c_ksr_freq = 0;
            chip.c_ksl_freq = 0;
            chip.c_ksl_block = 0;
            chip.c_multi = 0;
            chip.c_ksl = 0;
            chip.c_adrr.AsSpan().Clear();
            chip.c_sl = 0;
            chip.c_fnum = 0;
            chip.c_block = 0;
            chip.rm_enable = 0;
            chip.rm_noise = 0;
            chip.rm_select = 0;
            chip.rm_hh_bit2 = 0;
            chip.rm_hh_bit3 = 0;
            chip.rm_hh_bit7 = 0;
            chip.rm_hh_bit8 = 0;
            chip.rm_tc_bit3 = 0;
            chip.rm_tc_bit5 = 0;
            chip.output_m = 0;
            chip.output_r = 0;
        }
        private void OPLL_Reset(State chip, uint chip_type)
        {
            unchecked
            {
                uint i = default;
                ClearState(chip);
                chip.chip_type = chip_type;
                if ((chip_type == 1u))
                {
                    chip.rhythm = 32;
                    chip.rm_enable = unchecked((sbyte)(128));
                }
                switch (chip_type)
                {
                    case 1:
                        chip.patchrom = patch_ds1001;
                        break;
                    case 0:
                    case 2:
                    default:
                        chip.patchrom = patch_ym2413;
                        break;
                }
                for (i = 0u; (i < 18u); i++)
                {
                    chip.eg_state[(int)(i)] = 3;
                    chip.eg_level[(int)(i)] = 127;
                    chip.eg_out = 127;
                }
                chip.rm_select = unchecked((uint)((5 + 1)));
            }
        }
    }
}
