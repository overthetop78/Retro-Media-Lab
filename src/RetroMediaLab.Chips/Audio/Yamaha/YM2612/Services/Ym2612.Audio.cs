
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void YM2612Update(Span<int> buffer, int length)
    {
        unchecked
        {
            int i = default;
            int lt = default;
            int rt = default;
            refresh_fc_eg_chan(ym2612.CH[(int)(0)]);
            refresh_fc_eg_chan(ym2612.CH[(int)(1)]);
            if ((!((ym2612.OPN.ST.mode & unchecked((uint)(192))) != 0)))
            {
                refresh_fc_eg_chan(ym2612.CH[(int)(2)]);
            }
            else
            {
                if ((ym2612.CH[(int)(2)].SLOT[(int)(0)].Incr == (-1)))
                {
                    refresh_fc_eg_slot(ym2612.CH[(int)(2)].SLOT[(int)(0)], ym2612.OPN.SL3.fc[(int)(1)], unchecked((uint)(ym2612.OPN.SL3.kcode[(int)(1)])));
                    refresh_fc_eg_slot(ym2612.CH[(int)(2)].SLOT[(int)(2)], ym2612.OPN.SL3.fc[(int)(2)], unchecked((uint)(ym2612.OPN.SL3.kcode[(int)(2)])));
                    refresh_fc_eg_slot(ym2612.CH[(int)(2)].SLOT[(int)(1)], ym2612.OPN.SL3.fc[(int)(0)], unchecked((uint)(ym2612.OPN.SL3.kcode[(int)(0)])));
                    refresh_fc_eg_slot(ym2612.CH[(int)(2)].SLOT[(int)(3)], ym2612.CH[(int)(2)].fc, unchecked((uint)(ym2612.CH[(int)(2)].kcode)));
                }
            }
            refresh_fc_eg_chan(ym2612.CH[(int)(3)]);
            refresh_fc_eg_chan(ym2612.CH[(int)(4)]);
            refresh_fc_eg_chan(ym2612.CH[(int)(5)]);
            for (i = 0; (i < length); i++)
            {
                out_fm[(int)(0)] = 0;
                out_fm[(int)(1)] = 0;
                out_fm[(int)(2)] = 0;
                out_fm[(int)(3)] = 0;
                out_fm[(int)(4)] = 0;
                out_fm[(int)(5)] = 0;
                update_ssg_eg_channels(ym2612.CH);
                if ((!(ym2612.dacen != 0)))
                {
                    chan_calc(ym2612.CH, 6);
                }
                else
                {
                    out_fm[(int)(5)] = ym2612.dacout;
                    chan_calc(ym2612.CH, 5);
                }
                advance_lfo();
                ym2612.OPN.eg_timer++;
                if ((ym2612.OPN.eg_timer >= unchecked((uint)(3))))
                {
                    ym2612.OPN.eg_timer = unchecked((uint)(0));
                    ym2612.OPN.eg_cnt++;
                    if ((ym2612.OPN.eg_cnt == unchecked((uint)(4096)))) ym2612.OPN.eg_cnt = unchecked((uint)(1));
                    advance_eg_channels(ym2612.CH, ym2612.OPN.eg_cnt);
                }
                lt = rt = 0;
                for (int channel = 0; channel < 6; channel++)
                {
                    int value = Math.Clamp(out_fm[channel], -8192, 8191);
                    int left = (int)((uint)value & ym2612.OPN.pan[channel * 2]);
                    int right = (int)((uint)value & ym2612.OPN.pan[channel * 2 + 1]);
                    if (chip_type == YM2612_DISCRETE)
                    {
                        if (value < 0)
                        {
                            left -= (int)((4u - (ym2612.OPN.pan[channel * 2] & 1u)) << 5);
                            right -= (int)((4u - (ym2612.OPN.pan[channel * 2 + 1] & 1u)) << 5);
                        }
                        else
                        {
                            left += 4 << 5;
                            right += 4 << 5;
                        }
                    }
                    lt += left * _channelVolumes[channel] / 100;
                    rt += right * _channelVolumes[channel] / 100;
                }
                buffer[i * 2] = lt;
                buffer[i * 2 + 1] = rt;
                ym2612.OPN.SL3.key_csm <<= 1;
                INTERNAL_TIMER_A();
                if (((unchecked((int)(ym2612.OPN.SL3.key_csm)) & 2) != 0))
                {
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 0);
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 2);
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 1);
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 3);
                    ym2612.OPN.SL3.key_csm = unchecked((byte)(0));
                }
            }
            INTERNAL_TIMER_B(length);
        }
    }
}
