using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private static void WriteState(State value, Span<byte> state)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Cycles), value.cycles);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Channel), value.channel);
        BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.Mol), value.mol);
        BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.Mor), value.mor);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.WriteData), value.write_data);
        state[ContextLayout.WriteA] = unchecked((byte)value.write_a);
        state[ContextLayout.WriteD] = unchecked((byte)value.write_d);
        state[ContextLayout.WriteAEn] = unchecked((byte)value.write_a_en);
        state[ContextLayout.WriteDEn] = unchecked((byte)value.write_d_en);
        state[ContextLayout.WriteBusy] = unchecked((byte)value.write_busy);
        state[ContextLayout.WriteBusyCnt] = unchecked((byte)value.write_busy_cnt);
        state[ContextLayout.WriteFmAddress] = unchecked((byte)value.write_fm_address);
        state[ContextLayout.WriteFmData] = unchecked((byte)value.write_fm_data);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.WriteFmModeA), value.write_fm_mode_a);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.Address), value.address);
        state[ContextLayout.Data] = unchecked((byte)value.data);
        state[ContextLayout.PinTestIn] = unchecked((byte)value.pin_test_in);
        state[ContextLayout.Busy] = unchecked((byte)value.busy);
        state[ContextLayout.LfoEn] = unchecked((byte)value.lfo_en);
        state[ContextLayout.LfoFreq] = unchecked((byte)value.lfo_freq);
        state[ContextLayout.LfoPm] = unchecked((byte)value.lfo_pm);
        state[ContextLayout.LfoAm] = unchecked((byte)value.lfo_am);
        state[ContextLayout.LfoCnt] = unchecked((byte)value.lfo_cnt);
        state[ContextLayout.LfoInc] = unchecked((byte)value.lfo_inc);
        state[ContextLayout.LfoQuotient] = unchecked((byte)value.lfo_quotient);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.PgFnum), value.pg_fnum);
        state[ContextLayout.PgBlock] = unchecked((byte)value.pg_block);
        state[ContextLayout.PgKcode] = unchecked((byte)value.pg_kcode);
        for (int i = 0; i < 24; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.PgInc + i * 4), value.pg_inc[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.PgPhase + i * 4), value.pg_phase[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.PgReset + i * 1] = unchecked((byte)value.pg_reset[i]);
        }
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.PgRead), value.pg_read);
        state[ContextLayout.EgCycle] = unchecked((byte)value.eg_cycle);
        state[ContextLayout.EgCycleStop] = unchecked((byte)value.eg_cycle_stop);
        state[ContextLayout.EgShift] = unchecked((byte)value.eg_shift);
        state[ContextLayout.EgShiftLock] = unchecked((byte)value.eg_shift_lock);
        state[ContextLayout.EgTimerLowLock] = unchecked((byte)value.eg_timer_low_lock);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.EgTimer), value.eg_timer);
        state[ContextLayout.EgTimerInc] = unchecked((byte)value.eg_timer_inc);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.EgQuotient), value.eg_quotient);
        state[ContextLayout.EgCustomTimer] = unchecked((byte)value.eg_custom_timer);
        state[ContextLayout.EgRate] = unchecked((byte)value.eg_rate);
        state[ContextLayout.EgKsv] = unchecked((byte)value.eg_ksv);
        state[ContextLayout.EgInc] = unchecked((byte)value.eg_inc);
        state[ContextLayout.EgRatemax] = unchecked((byte)value.eg_ratemax);
        for (int i = 0; i < 2; i++)
        {
            state[ContextLayout.EgSl + i * 1] = unchecked((byte)value.eg_sl[i]);
        }
        state[ContextLayout.EgLfoAm] = unchecked((byte)value.eg_lfo_am);
        for (int i = 0; i < 2; i++)
        {
            state[ContextLayout.EgTl + i * 1] = unchecked((byte)value.eg_tl[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgState + i * 1] = unchecked((byte)value.eg_state[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.EgLevel + i * 2), value.eg_level[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.EgOut + i * 2), value.eg_out[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgKon + i * 1] = unchecked((byte)value.eg_kon[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgKonCsm + i * 1] = unchecked((byte)value.eg_kon_csm[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgKonLatch + i * 1] = unchecked((byte)value.eg_kon_latch[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgSsgEnable + i * 1] = unchecked((byte)value.eg_ssg_enable[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgSsgPgrstLatch + i * 1] = unchecked((byte)value.eg_ssg_pgrst_latch[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgSsgRepeatLatch + i * 1] = unchecked((byte)value.eg_ssg_repeat_latch[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgSsgHoldUpLatch + i * 1] = unchecked((byte)value.eg_ssg_hold_up_latch[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgSsgDir + i * 1] = unchecked((byte)value.eg_ssg_dir[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.EgSsgInv + i * 1] = unchecked((byte)value.eg_ssg_inv[i]);
        }
        for (int i = 0; i < 2; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.EgRead + i * 4), value.eg_read[i]);
        }
        state[ContextLayout.EgReadInc] = unchecked((byte)value.eg_read_inc);
        for (int i = 0; i < 12; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.FmOp1 + i * 2), value.fm_op1[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.FmOp2 + i * 2), value.fm_op2[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.FmOut + i * 2), value.fm_out[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.FmMod + i * 2), value.fm_mod[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.ChAcc + i * 2), value.ch_acc[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.ChOut + i * 2), value.ch_out[i]);
        }
        BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.ChLock), value.ch_lock);
        state[ContextLayout.ChLockL] = unchecked((byte)value.ch_lock_l);
        state[ContextLayout.ChLockR] = unchecked((byte)value.ch_lock_r);
        BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.ChRead), value.ch_read);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.TimerACnt), value.timer_a_cnt);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.TimerAReg), value.timer_a_reg);
        state[ContextLayout.TimerALoadLock] = unchecked((byte)value.timer_a_load_lock);
        state[ContextLayout.TimerALoad] = unchecked((byte)value.timer_a_load);
        state[ContextLayout.TimerAEnable] = unchecked((byte)value.timer_a_enable);
        state[ContextLayout.TimerAReset] = unchecked((byte)value.timer_a_reset);
        state[ContextLayout.TimerALoadLatch] = unchecked((byte)value.timer_a_load_latch);
        state[ContextLayout.TimerAOverflowFlag] = unchecked((byte)value.timer_a_overflow_flag);
        state[ContextLayout.TimerAOverflow] = unchecked((byte)value.timer_a_overflow);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.TimerBCnt), value.timer_b_cnt);
        state[ContextLayout.TimerBSubcnt] = unchecked((byte)value.timer_b_subcnt);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.TimerBReg), value.timer_b_reg);
        state[ContextLayout.TimerBLoadLock] = unchecked((byte)value.timer_b_load_lock);
        state[ContextLayout.TimerBLoad] = unchecked((byte)value.timer_b_load);
        state[ContextLayout.TimerBEnable] = unchecked((byte)value.timer_b_enable);
        state[ContextLayout.TimerBReset] = unchecked((byte)value.timer_b_reset);
        state[ContextLayout.TimerBLoadLatch] = unchecked((byte)value.timer_b_load_latch);
        state[ContextLayout.TimerBOverflowFlag] = unchecked((byte)value.timer_b_overflow_flag);
        state[ContextLayout.TimerBOverflow] = unchecked((byte)value.timer_b_overflow);
        for (int i = 0; i < 8; i++)
        {
            state[ContextLayout.ModeTest21 + i * 1] = unchecked((byte)value.mode_test_21[i]);
        }
        for (int i = 0; i < 8; i++)
        {
            state[ContextLayout.ModeTest2c + i * 1] = unchecked((byte)value.mode_test_2c[i]);
        }
        state[ContextLayout.ModeCh3] = unchecked((byte)value.mode_ch3);
        state[ContextLayout.ModeKonChannel] = unchecked((byte)value.mode_kon_channel);
        for (int i = 0; i < 4; i++)
        {
            state[ContextLayout.ModeKonOperator + i * 1] = unchecked((byte)value.mode_kon_operator[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.ModeKon + i * 1] = unchecked((byte)value.mode_kon[i]);
        }
        state[ContextLayout.ModeCsm] = unchecked((byte)value.mode_csm);
        state[ContextLayout.ModeKonCsm] = unchecked((byte)value.mode_kon_csm);
        state[ContextLayout.Dacen] = unchecked((byte)value.dacen);
        BinaryPrimitives.WriteInt16LittleEndian(state.Slice(ContextLayout.Dacdata), value.dacdata);
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Ks + i * 1] = unchecked((byte)value.ks[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Ar + i * 1] = unchecked((byte)value.ar[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Sr + i * 1] = unchecked((byte)value.sr[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Dt + i * 1] = unchecked((byte)value.dt[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Multi + i * 1] = unchecked((byte)value.multi[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Sl + i * 1] = unchecked((byte)value.sl[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Rr + i * 1] = unchecked((byte)value.rr[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Dr + i * 1] = unchecked((byte)value.dr[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Am + i * 1] = unchecked((byte)value.am[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.Tl + i * 1] = unchecked((byte)value.tl[i]);
        }
        for (int i = 0; i < 24; i++)
        {
            state[ContextLayout.SsgEg + i * 1] = unchecked((byte)value.ssg_eg[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.Fnum + i * 2), value.fnum[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Block + i * 1] = unchecked((byte)value.block[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Kcode + i * 1] = unchecked((byte)value.kcode[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.Fnum3ch + i * 2), value.fnum_3ch[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Block3ch + i * 1] = unchecked((byte)value.block_3ch[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Kcode3ch + i * 1] = unchecked((byte)value.kcode_3ch[i]);
        }
        state[ContextLayout.RegA4] = unchecked((byte)value.reg_a4);
        state[ContextLayout.RegAc] = unchecked((byte)value.reg_ac);
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Connect + i * 1] = unchecked((byte)value.connect[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Fb + i * 1] = unchecked((byte)value.fb[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.PanL + i * 1] = unchecked((byte)value.pan_l[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.PanR + i * 1] = unchecked((byte)value.pan_r[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Ams + i * 1] = unchecked((byte)value.ams[i]);
        }
        for (int i = 0; i < 6; i++)
        {
            state[ContextLayout.Pms + i * 1] = unchecked((byte)value.pms[i]);
        }
        state[ContextLayout.Status] = unchecked((byte)value.status);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.StatusTime), value.status_time);
    }

    private static void ReadState(State value, ReadOnlySpan<byte> state)
    {
        value.cycles = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Cycles));
        value.channel = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Channel));
        value.mol = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.Mol));
        value.mor = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.Mor));
        value.write_data = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.WriteData));
        value.write_a = unchecked((byte)state[ContextLayout.WriteA]);
        value.write_d = unchecked((byte)state[ContextLayout.WriteD]);
        value.write_a_en = unchecked((byte)state[ContextLayout.WriteAEn]);
        value.write_d_en = unchecked((byte)state[ContextLayout.WriteDEn]);
        value.write_busy = unchecked((byte)state[ContextLayout.WriteBusy]);
        value.write_busy_cnt = unchecked((byte)state[ContextLayout.WriteBusyCnt]);
        value.write_fm_address = unchecked((byte)state[ContextLayout.WriteFmAddress]);
        value.write_fm_data = unchecked((byte)state[ContextLayout.WriteFmData]);
        value.write_fm_mode_a = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.WriteFmModeA));
        value.address = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.Address));
        value.data = unchecked((byte)state[ContextLayout.Data]);
        value.pin_test_in = unchecked((byte)state[ContextLayout.PinTestIn]);
        value.busy = unchecked((byte)state[ContextLayout.Busy]);
        value.lfo_en = unchecked((byte)state[ContextLayout.LfoEn]);
        value.lfo_freq = unchecked((byte)state[ContextLayout.LfoFreq]);
        value.lfo_pm = unchecked((byte)state[ContextLayout.LfoPm]);
        value.lfo_am = unchecked((byte)state[ContextLayout.LfoAm]);
        value.lfo_cnt = unchecked((byte)state[ContextLayout.LfoCnt]);
        value.lfo_inc = unchecked((byte)state[ContextLayout.LfoInc]);
        value.lfo_quotient = unchecked((byte)state[ContextLayout.LfoQuotient]);
        value.pg_fnum = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.PgFnum));
        value.pg_block = unchecked((byte)state[ContextLayout.PgBlock]);
        value.pg_kcode = unchecked((byte)state[ContextLayout.PgKcode]);
        for (int i = 0; i < 24; i++)
        {
            value.pg_inc[i] = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.PgInc + i * 4));
        }
        for (int i = 0; i < 24; i++)
        {
            value.pg_phase[i] = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.PgPhase + i * 4));
        }
        for (int i = 0; i < 24; i++)
        {
            value.pg_reset[i] = unchecked((byte)state[ContextLayout.PgReset + i * 1]);
        }
        value.pg_read = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.PgRead));
        value.eg_cycle = unchecked((byte)state[ContextLayout.EgCycle]);
        value.eg_cycle_stop = unchecked((byte)state[ContextLayout.EgCycleStop]);
        value.eg_shift = unchecked((byte)state[ContextLayout.EgShift]);
        value.eg_shift_lock = unchecked((byte)state[ContextLayout.EgShiftLock]);
        value.eg_timer_low_lock = unchecked((byte)state[ContextLayout.EgTimerLowLock]);
        value.eg_timer = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.EgTimer));
        value.eg_timer_inc = unchecked((byte)state[ContextLayout.EgTimerInc]);
        value.eg_quotient = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.EgQuotient));
        value.eg_custom_timer = unchecked((byte)state[ContextLayout.EgCustomTimer]);
        value.eg_rate = unchecked((byte)state[ContextLayout.EgRate]);
        value.eg_ksv = unchecked((byte)state[ContextLayout.EgKsv]);
        value.eg_inc = unchecked((byte)state[ContextLayout.EgInc]);
        value.eg_ratemax = unchecked((byte)state[ContextLayout.EgRatemax]);
        for (int i = 0; i < 2; i++)
        {
            value.eg_sl[i] = unchecked((byte)state[ContextLayout.EgSl + i * 1]);
        }
        value.eg_lfo_am = unchecked((byte)state[ContextLayout.EgLfoAm]);
        for (int i = 0; i < 2; i++)
        {
            value.eg_tl[i] = unchecked((byte)state[ContextLayout.EgTl + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_state[i] = unchecked((byte)state[ContextLayout.EgState + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_level[i] = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.EgLevel + i * 2));
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_out[i] = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.EgOut + i * 2));
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_kon[i] = unchecked((byte)state[ContextLayout.EgKon + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_kon_csm[i] = unchecked((byte)state[ContextLayout.EgKonCsm + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_kon_latch[i] = unchecked((byte)state[ContextLayout.EgKonLatch + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_ssg_enable[i] = unchecked((byte)state[ContextLayout.EgSsgEnable + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_ssg_pgrst_latch[i] = unchecked((byte)state[ContextLayout.EgSsgPgrstLatch + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_ssg_repeat_latch[i] = unchecked((byte)state[ContextLayout.EgSsgRepeatLatch + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_ssg_hold_up_latch[i] = unchecked((byte)state[ContextLayout.EgSsgHoldUpLatch + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_ssg_dir[i] = unchecked((byte)state[ContextLayout.EgSsgDir + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.eg_ssg_inv[i] = unchecked((byte)state[ContextLayout.EgSsgInv + i * 1]);
        }
        for (int i = 0; i < 2; i++)
        {
            value.eg_read[i] = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.EgRead + i * 4));
        }
        value.eg_read_inc = unchecked((byte)state[ContextLayout.EgReadInc]);
        for (int i = 0; i < 12; i++)
        {
            value.fm_op1[i] = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.FmOp1 + i * 2));
        }
        for (int i = 0; i < 6; i++)
        {
            value.fm_op2[i] = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.FmOp2 + i * 2));
        }
        for (int i = 0; i < 24; i++)
        {
            value.fm_out[i] = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.FmOut + i * 2));
        }
        for (int i = 0; i < 24; i++)
        {
            value.fm_mod[i] = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.FmMod + i * 2));
        }
        for (int i = 0; i < 6; i++)
        {
            value.ch_acc[i] = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.ChAcc + i * 2));
        }
        for (int i = 0; i < 6; i++)
        {
            value.ch_out[i] = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.ChOut + i * 2));
        }
        value.ch_lock = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.ChLock));
        value.ch_lock_l = unchecked((byte)state[ContextLayout.ChLockL]);
        value.ch_lock_r = unchecked((byte)state[ContextLayout.ChLockR]);
        value.ch_read = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.ChRead));
        value.timer_a_cnt = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.TimerACnt));
        value.timer_a_reg = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.TimerAReg));
        value.timer_a_load_lock = unchecked((byte)state[ContextLayout.TimerALoadLock]);
        value.timer_a_load = unchecked((byte)state[ContextLayout.TimerALoad]);
        value.timer_a_enable = unchecked((byte)state[ContextLayout.TimerAEnable]);
        value.timer_a_reset = unchecked((byte)state[ContextLayout.TimerAReset]);
        value.timer_a_load_latch = unchecked((byte)state[ContextLayout.TimerALoadLatch]);
        value.timer_a_overflow_flag = unchecked((byte)state[ContextLayout.TimerAOverflowFlag]);
        value.timer_a_overflow = unchecked((byte)state[ContextLayout.TimerAOverflow]);
        value.timer_b_cnt = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.TimerBCnt));
        value.timer_b_subcnt = unchecked((byte)state[ContextLayout.TimerBSubcnt]);
        value.timer_b_reg = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.TimerBReg));
        value.timer_b_load_lock = unchecked((byte)state[ContextLayout.TimerBLoadLock]);
        value.timer_b_load = unchecked((byte)state[ContextLayout.TimerBLoad]);
        value.timer_b_enable = unchecked((byte)state[ContextLayout.TimerBEnable]);
        value.timer_b_reset = unchecked((byte)state[ContextLayout.TimerBReset]);
        value.timer_b_load_latch = unchecked((byte)state[ContextLayout.TimerBLoadLatch]);
        value.timer_b_overflow_flag = unchecked((byte)state[ContextLayout.TimerBOverflowFlag]);
        value.timer_b_overflow = unchecked((byte)state[ContextLayout.TimerBOverflow]);
        for (int i = 0; i < 8; i++)
        {
            value.mode_test_21[i] = unchecked((byte)state[ContextLayout.ModeTest21 + i * 1]);
        }
        for (int i = 0; i < 8; i++)
        {
            value.mode_test_2c[i] = unchecked((byte)state[ContextLayout.ModeTest2c + i * 1]);
        }
        value.mode_ch3 = unchecked((byte)state[ContextLayout.ModeCh3]);
        value.mode_kon_channel = unchecked((byte)state[ContextLayout.ModeKonChannel]);
        for (int i = 0; i < 4; i++)
        {
            value.mode_kon_operator[i] = unchecked((byte)state[ContextLayout.ModeKonOperator + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.mode_kon[i] = unchecked((byte)state[ContextLayout.ModeKon + i * 1]);
        }
        value.mode_csm = unchecked((byte)state[ContextLayout.ModeCsm]);
        value.mode_kon_csm = unchecked((byte)state[ContextLayout.ModeKonCsm]);
        value.dacen = unchecked((byte)state[ContextLayout.Dacen]);
        value.dacdata = BinaryPrimitives.ReadInt16LittleEndian(state.Slice(ContextLayout.Dacdata));
        for (int i = 0; i < 24; i++)
        {
            value.ks[i] = unchecked((byte)state[ContextLayout.Ks + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.ar[i] = unchecked((byte)state[ContextLayout.Ar + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.sr[i] = unchecked((byte)state[ContextLayout.Sr + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.dt[i] = unchecked((byte)state[ContextLayout.Dt + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.multi[i] = unchecked((byte)state[ContextLayout.Multi + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.sl[i] = unchecked((byte)state[ContextLayout.Sl + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.rr[i] = unchecked((byte)state[ContextLayout.Rr + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.dr[i] = unchecked((byte)state[ContextLayout.Dr + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.am[i] = unchecked((byte)state[ContextLayout.Am + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.tl[i] = unchecked((byte)state[ContextLayout.Tl + i * 1]);
        }
        for (int i = 0; i < 24; i++)
        {
            value.ssg_eg[i] = unchecked((byte)state[ContextLayout.SsgEg + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.fnum[i] = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.Fnum + i * 2));
        }
        for (int i = 0; i < 6; i++)
        {
            value.block[i] = unchecked((byte)state[ContextLayout.Block + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.kcode[i] = unchecked((byte)state[ContextLayout.Kcode + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.fnum_3ch[i] = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.Fnum3ch + i * 2));
        }
        for (int i = 0; i < 6; i++)
        {
            value.block_3ch[i] = unchecked((byte)state[ContextLayout.Block3ch + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.kcode_3ch[i] = unchecked((byte)state[ContextLayout.Kcode3ch + i * 1]);
        }
        value.reg_a4 = unchecked((byte)state[ContextLayout.RegA4]);
        value.reg_ac = unchecked((byte)state[ContextLayout.RegAc]);
        for (int i = 0; i < 6; i++)
        {
            value.connect[i] = unchecked((byte)state[ContextLayout.Connect + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.fb[i] = unchecked((byte)state[ContextLayout.Fb + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.pan_l[i] = unchecked((byte)state[ContextLayout.PanL + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.pan_r[i] = unchecked((byte)state[ContextLayout.PanR + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.ams[i] = unchecked((byte)state[ContextLayout.Ams + i * 1]);
        }
        for (int i = 0; i < 6; i++)
        {
            value.pms[i] = unchecked((byte)state[ContextLayout.Pms + i * 1]);
        }
        value.status = unchecked((byte)state[ContextLayout.Status]);
        value.status_time = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.StatusTime));
    }
}
