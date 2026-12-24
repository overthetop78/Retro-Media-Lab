
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{


    public void Reset()
    {
        State chip = _state;
        unchecked
        {
            uint i = default;
            chip.cycles = 0;
            chip.channel = 0;
            chip.mol = 0;
            chip.mor = 0;
            chip.write_data = 0;
            chip.write_a = 0;
            chip.write_d = 0;
            chip.write_a_en = 0;
            chip.write_d_en = 0;
            chip.write_busy = 0;
            chip.write_busy_cnt = 0;
            chip.write_fm_address = 0;
            chip.write_fm_data = 0;
            chip.write_fm_mode_a = 0;
            chip.address = 0;
            chip.data = 0;
            chip.pin_test_in = 0;
            chip.busy = 0;
            chip.lfo_en = 0;
            chip.lfo_freq = 0;
            chip.lfo_pm = 0;
            chip.lfo_am = 0;
            chip.lfo_cnt = 0;
            chip.lfo_inc = 0;
            chip.lfo_quotient = 0;
            chip.pg_fnum = 0;
            chip.pg_block = 0;
            chip.pg_kcode = 0;
            chip.pg_inc.AsSpan().Clear();
            chip.pg_phase.AsSpan().Clear();
            chip.pg_reset.AsSpan().Clear();
            chip.pg_read = 0;
            chip.eg_cycle = 0;
            chip.eg_cycle_stop = 0;
            chip.eg_shift = 0;
            chip.eg_shift_lock = 0;
            chip.eg_timer_low_lock = 0;
            chip.eg_timer = 0;
            chip.eg_timer_inc = 0;
            chip.eg_quotient = 0;
            chip.eg_custom_timer = 0;
            chip.eg_rate = 0;
            chip.eg_ksv = 0;
            chip.eg_inc = 0;
            chip.eg_ratemax = 0;
            chip.eg_sl.AsSpan().Clear();
            chip.eg_lfo_am = 0;
            chip.eg_tl.AsSpan().Clear();
            chip.eg_kon.AsSpan().Clear();
            chip.eg_kon_csm.AsSpan().Clear();
            chip.eg_kon_latch.AsSpan().Clear();
            chip.eg_ssg_enable.AsSpan().Clear();
            chip.eg_ssg_pgrst_latch.AsSpan().Clear();
            chip.eg_ssg_repeat_latch.AsSpan().Clear();
            chip.eg_ssg_hold_up_latch.AsSpan().Clear();
            chip.eg_ssg_dir.AsSpan().Clear();
            chip.eg_ssg_inv.AsSpan().Clear();
            chip.eg_read.AsSpan().Clear();
            chip.eg_read_inc = 0;
            chip.fm_op1.AsSpan().Clear();
            chip.fm_op2.AsSpan().Clear();
            chip.fm_out.AsSpan().Clear();
            chip.fm_mod.AsSpan().Clear();
            chip.ch_acc.AsSpan().Clear();
            chip.ch_out.AsSpan().Clear();
            chip.ch_lock = 0;
            chip.ch_lock_l = 0;
            chip.ch_lock_r = 0;
            chip.ch_read = 0;
            chip.timer_a_cnt = 0;
            chip.timer_a_reg = 0;
            chip.timer_a_load_lock = 0;
            chip.timer_a_load = 0;
            chip.timer_a_enable = 0;
            chip.timer_a_reset = 0;
            chip.timer_a_load_latch = 0;
            chip.timer_a_overflow_flag = 0;
            chip.timer_a_overflow = 0;
            chip.timer_b_cnt = 0;
            chip.timer_b_subcnt = 0;
            chip.timer_b_reg = 0;
            chip.timer_b_load_lock = 0;
            chip.timer_b_load = 0;
            chip.timer_b_enable = 0;
            chip.timer_b_reset = 0;
            chip.timer_b_load_latch = 0;
            chip.timer_b_overflow_flag = 0;
            chip.timer_b_overflow = 0;
            chip.mode_test_21.AsSpan().Clear();
            chip.mode_test_2c.AsSpan().Clear();
            chip.mode_ch3 = 0;
            chip.mode_kon_channel = 0;
            chip.mode_kon_operator.AsSpan().Clear();
            chip.mode_kon.AsSpan().Clear();
            chip.mode_csm = 0;
            chip.mode_kon_csm = 0;
            chip.dacen = 0;
            chip.dacdata = 0;
            chip.ks.AsSpan().Clear();
            chip.ar.AsSpan().Clear();
            chip.sr.AsSpan().Clear();
            chip.dt.AsSpan().Clear();
            chip.sl.AsSpan().Clear();
            chip.rr.AsSpan().Clear();
            chip.dr.AsSpan().Clear();
            chip.am.AsSpan().Clear();
            chip.tl.AsSpan().Clear();
            chip.ssg_eg.AsSpan().Clear();
            chip.fnum.AsSpan().Clear();
            chip.block.AsSpan().Clear();
            chip.kcode.AsSpan().Clear();
            chip.fnum_3ch.AsSpan().Clear();
            chip.block_3ch.AsSpan().Clear();
            chip.kcode_3ch.AsSpan().Clear();
            chip.reg_a4 = 0;
            chip.reg_ac = 0;
            chip.connect.AsSpan().Clear();
            chip.fb.AsSpan().Clear();
            chip.ams.AsSpan().Clear();
            chip.pms.AsSpan().Clear();
            chip.status = 0;
            chip.status_time = 0;
            for (i = unchecked((uint)(0)); (i < unchecked((uint)(OperatorCount))); i++)
            {
                chip.eg_out[(int)(i)] = unchecked((ushort)(1023));
                chip.eg_level[(int)(i)] = unchecked((ushort)(1023));
                chip.eg_state[(int)(i)] = unchecked((byte)(EnvelopePhase.Release));
                chip.multi[(int)(i)] = unchecked((byte)(1));
            }
            for (i = unchecked((uint)(0)); (i < unchecked((uint)(ChannelCount))); i++)
            {
                chip.pan_l[(int)(i)] = unchecked((byte)(1));
                chip.pan_r[(int)(i)] = unchecked((byte)(1));
            }
        }
    }
}
