
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void CALC_FCSLOT(ChannelState CH, OperatorState SLOT)
        {
            unchecked
            {
                int ksr = default;
                uint SLOT_rs = default;
                uint SLOT_dp = default;
                SLOT.freq = (CH.fc * unchecked((uint)(SLOT.mul)));
                ksr = (unchecked((int)(CH.kcode)) >> unchecked((int)(SLOT.KSR)));
                if ((unchecked((int)(SLOT.ksr)) != ksr))
                {
                    SLOT.ksr = unchecked((byte)(ksr));
                    if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) >= unchecked((uint)((16 + 60)))))
                    {
                        SLOT.eg_sh_ar = 13;
                        SLOT.eg_sel_ar = unchecked((ushort)((0 * 16)));
                    }
                    else if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) >= unchecked((uint)((16 + 48)))))
                    {
                        SLOT.eg_sh_ar = 0;
                        SLOT.eg_sel_ar = unchecked((ushort)((unchecked((int)(eg_rate_select[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))])) + (4 * 16))));
                    }
                    else
                    {
                        SLOT.eg_sh_ar = eg_rate_shift[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))];
                        SLOT.eg_sel_ar = unchecked((ushort)(eg_rate_select[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))]));
                    }
                    SLOT.eg_sh_dr = eg_rate_shift[(int)((SLOT.dr + unchecked((uint)(SLOT.ksr))))];
                    SLOT.eg_sel_dr = eg_rate_select[(int)((SLOT.dr + unchecked((uint)(SLOT.ksr))))];
                    SLOT.eg_sh_rr = eg_rate_shift[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
                    SLOT.eg_sel_rr = eg_rate_select[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
                }
                if ((CH.sus != 0)) SLOT_rs = unchecked((uint)((16 + (5 << 2)))); else SLOT_rs = unchecked((uint)((16 + (7 << 2))));
                SLOT.eg_sh_rs = eg_rate_shift[(int)((SLOT_rs + unchecked((uint)(SLOT.ksr))))];
                SLOT.eg_sel_rs = eg_rate_select[(int)((SLOT_rs + unchecked((uint)(SLOT.ksr))))];
                SLOT_dp = unchecked((uint)((16 + (12 << 2))));
                SLOT.eg_sh_dp = eg_rate_shift[(int)((SLOT_dp + unchecked((uint)(SLOT.ksr))))];
                SLOT.eg_sel_dp = eg_rate_select[(int)((SLOT_dp + unchecked((uint)(SLOT.ksr))))];
            }
        }
    }
}
