
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void set_det_mul(Channel.State CH, Operator.State SLOT, int v)
    {
        unchecked
        {
            SLOT.mul = unchecked((uint)((((v & 15) != 0) ? ((v & 15) * 2) : 1)));
            SLOT.DetuneIndex = (v >> 4) & 7;
            CH.SLOT[(int)(0)].Incr = (-1);
        }
    }
    private void set_tl(Operator.State SLOT, int v)
    {
        unchecked
        {
            SLOT.tl = unchecked((uint)(((v & 127) << (10 - 7))));
            if (((((unchecked((int)(SLOT.ssg)) & 8) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0)) && (unchecked((int)(SLOT.state)) > 1))) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
        }
    }
    private void set_ar_ksr(Channel.State CH, Operator.State SLOT, int v)
    {
        unchecked
        {
            byte old_KSR = SLOT.KSR;
            SLOT.ar = unchecked((uint)((((v & 31) != 0) ? (32 + ((v & 31) << 1)) : 0)));
            SLOT.KSR = unchecked((byte)((3 - (v >> 6))));
            if ((unchecked((int)(SLOT.KSR)) != unchecked((int)(old_KSR))))
            {
                CH.SLOT[(int)(0)].Incr = (-1);
            }
            if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) < unchecked((uint)((32 + 62)))))
            {
                SLOT.eg_sh_ar = eg_rate_shift[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))];
                SLOT.eg_sel_ar = eg_rate_select[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))];
            }
            else
            {
                SLOT.eg_sh_ar = unchecked((byte)(0));
                SLOT.eg_sel_ar = unchecked((byte)((18 * 8)));
            }
        }
    }
    private void set_dr(Operator.State SLOT, int v)
    {
        unchecked
        {
            SLOT.d1r = unchecked((uint)((((v & 31) != 0) ? (32 + ((v & 31) << 1)) : 0)));
            SLOT.eg_sh_d1r = eg_rate_shift[(int)((SLOT.d1r + unchecked((uint)(SLOT.ksr))))];
            SLOT.eg_sel_d1r = eg_rate_select[(int)((SLOT.d1r + unchecked((uint)(SLOT.ksr))))];
        }
    }
    private void set_sr(Operator.State SLOT, int v)
    {
        unchecked
        {
            SLOT.d2r = unchecked((uint)((((v & 31) != 0) ? (32 + ((v & 31) << 1)) : 0)));
            SLOT.eg_sh_d2r = eg_rate_shift[(int)((SLOT.d2r + unchecked((uint)(SLOT.ksr))))];
            SLOT.eg_sel_d2r = eg_rate_select[(int)((SLOT.d2r + unchecked((uint)(SLOT.ksr))))];
        }
    }
    private void set_sl_rr(Operator.State SLOT, int v)
    {
        unchecked
        {
            SLOT.sl = sl_table[(int)((v >> 4))];
            if (((unchecked((int)(SLOT.state)) == 3) && (SLOT.volume >= unchecked((int)(SLOT.sl))))) SLOT.state = unchecked((byte)(2));
            SLOT.rr = unchecked((uint)((34 + ((v & 15) << 2))));
            SLOT.eg_sh_rr = eg_rate_shift[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
            SLOT.eg_sel_rr = eg_rate_select[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
        }
    }
    private void OPNWriteReg(int r, int v)
    {
        unchecked
        {
            Channel.State CH = default;
            Operator.State SLOT = default;
            byte c = unchecked((byte)((r & 3)));
            if ((unchecked((int)(c)) == 3)) return;
            if ((r >= 256)) c += unchecked((byte)(3));
            CH = ym2612.CH[(int)(c)];
            SLOT = CH.SLOT[(int)(((r >> 2) & 3))];
            switch ((r & 240))
            {
                case 48:
                    set_det_mul(CH, SLOT, v);
                    break;
                case 64:
                    set_tl(SLOT, v);
                    break;
                case 80:
                    set_ar_ksr(CH, SLOT, v);
                    break;
                case 96:
                    set_dr(SLOT, v);
                    SLOT.AMmask = unchecked((uint)((((v & 128) != 0) ? (~0) : 0)));
                    break;
                case 112:
                    set_sr(SLOT, v);
                    break;
                case 128:
                    set_sl_rr(SLOT, v);
                    break;
                case 144:
                    SLOT.ssg = unchecked((byte)((v & 15)));
                    if ((unchecked((int)(SLOT.state)) > 1))
                    {
                        if ((((unchecked((int)(SLOT.ssg)) & 8) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0))) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                    }
                    break;
                case 160:
                    switch (((r >> 2) & 3))
                    {
                        case 0:
                            {
                                uint fn = ((unchecked((uint)((unchecked((int)(ym2612.OPN.ST.fn_h)) & 7))) << 8) + unchecked((uint)(v)));
                                byte blk = unchecked((byte)((unchecked((int)(ym2612.OPN.ST.fn_h)) >> 3)));
                                CH.kcode = unchecked((byte)(((unchecked((int)(blk)) << 2) | unchecked((int)(opn_fktable[(int)((fn >> 7))])))));
                                CH.fc = ((fn << unchecked((int)(blk))) >> 1);
                                CH.block_fnum = (unchecked((uint)((unchecked((int)(blk)) << 11))) | fn);
                                CH.SLOT[(int)(0)].Incr = (-1);
                                break;
                            }
                        case 1:
                            ym2612.OPN.ST.fn_h = unchecked((byte)((v & 63)));
                            break;
                        case 2:
                            if ((r < 256))
                            {
                                uint fn = ((unchecked((uint)((unchecked((int)(ym2612.OPN.SL3.fn_h)) & 7))) << 8) + unchecked((uint)(v)));
                                byte blk = unchecked((byte)((unchecked((int)(ym2612.OPN.SL3.fn_h)) >> 3)));
                                ym2612.OPN.SL3.kcode[(int)(c)] = unchecked((byte)(((unchecked((int)(blk)) << 2) | unchecked((int)(opn_fktable[(int)((fn >> 7))])))));
                                ym2612.OPN.SL3.fc[(int)(c)] = ((fn << unchecked((int)(blk))) >> 1);
                                ym2612.OPN.SL3.block_fnum[(int)(c)] = (unchecked((uint)((unchecked((int)(blk)) << 11))) | fn);
                                ym2612.CH[(int)(2)].SLOT[(int)(0)].Incr = (-1);
                            }
                            break;
                        case 3:
                            if ((r < 256)) ym2612.OPN.SL3.fn_h = unchecked((byte)((v & 63)));
                            break;
                    }
                    break;
                case 176:
                    switch (((r >> 2) & 3))
                    {
                        case 0:
                            {
                                CH.ALGO = unchecked((byte)((v & 7)));
                                CH.FB = unchecked((byte)((10 - ((v >> 3) & 7))));
                                setup_connection(CH, unchecked((int)(c)));
                                break;
                            }
                        case 1:
                            CH.pms = ((v & 7) * 32);
                            CH.ams = lfo_ams_depth_shift[(int)(((v >> 4) & 3))];
                            ym2612.OPN.pan[(int)((unchecked((int)(c)) * 2))] = (((v & 128) != 0) ? 4294967295u : unchecked((uint)(0)));
                            ym2612.OPN.pan[(int)(((unchecked((int)(c)) * 2) + 1))] = (((v & 64) != 0) ? 4294967295u : unchecked((uint)(0)));
                            break;
                    }
                    break;
            }
        }
    }
}
