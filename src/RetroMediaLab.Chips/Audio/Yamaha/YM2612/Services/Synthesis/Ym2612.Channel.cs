
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void chan_calc(Channel.State[] channels, int num)
    {
        unchecked
        {
            for (int channelIndex = 0; channelIndex < num; channelIndex++)
            {
                Channel.State CH = channels[channelIndex];
                Operator.State slot1 = CH.SLOT[0];
                Operator.State slot2 = CH.SLOT[2];
                Operator.State slot3 = CH.SLOT[1];
                Operator.State slot4 = CH.SLOT[3];
                int output = 0;
                uint AM = (ym2612.OPN.LFO_AM >> unchecked((int)(CH.ams)));
                uint eg_out = (slot1.vol_out + (AM & slot1.AMmask));
                int maskIndex = CH.ALGO << 2;
                m2 = (c1 = (c2 = (mem = 0)));
                _signals[CH.mem_connectIndex] = CH.mem_value;
                if ((eg_out < unchecked((uint)((((13 * 2) * 256) >> 3)))))
                {
                    if ((unchecked((int)(CH.FB)) < 10)) output = ((CH.op1_out[(int)(0)] + CH.op1_out[(int)(1)]) >> unchecked((int)(CH.FB)));
                    output = op_calc1(slot1.phase, eg_out, unchecked((uint)(output)), op_mask[maskIndex + 0]);
                }
                CH.op1_out[(int)(0)] = CH.op1_out[(int)(1)];
                CH.op1_out[(int)(1)] = output;
                if (CH.connect1Index < 0)
                {
                    mem = (c1 = (c2 = output));
                }
                else
                {
                    _signals[CH.connect1Index] = output;
                }
                eg_out = (slot3.vol_out + (AM & slot3.AMmask));
                if ((eg_out < unchecked((uint)((((13 * 2) * 256) >> 3))))) _signals[CH.connect3Index] += op_calc(slot3.phase, eg_out, unchecked((uint)(m2)), op_mask[maskIndex + 2]);
                eg_out = (slot2.vol_out + (AM & slot2.AMmask));
                if ((eg_out < unchecked((uint)((((13 * 2) * 256) >> 3))))) _signals[CH.connect2Index] += op_calc(slot2.phase, eg_out, unchecked((uint)(c1)), op_mask[maskIndex + 1]);
                eg_out = (slot4.vol_out + (AM & slot4.AMmask));
                if ((eg_out < unchecked((uint)((((13 * 2) * 256) >> 3))))) _signals[CH.connect4Index] += op_calc(slot4.phase, eg_out, unchecked((uint)(c2)), op_mask[maskIndex + 3]);
                CH.mem_value = mem;
                if ((CH.pms != 0))
                {
                    if ((((ym2612.OPN.ST.mode & unchecked((uint)(192))) != 0) && (channelIndex == 2)))
                    {
                        byte kc = ym2612.CH[(int)(2)].kcode;
                        uint pm = (unchecked((uint)(ym2612.CH[(int)(2)].pms)) + ym2612.OPN.LFO_PM);
                        update_phase_lfo_slot(slot1, pm, kc, ym2612.OPN.SL3.block_fnum[(int)(1)]);
                        update_phase_lfo_slot(slot2, pm, kc, ym2612.OPN.SL3.block_fnum[(int)(2)]);
                        update_phase_lfo_slot(slot3, pm, kc, ym2612.OPN.SL3.block_fnum[(int)(0)]);
                        update_phase_lfo_slot(slot4, pm, kc, ym2612.CH[(int)(2)].block_fnum);
                    }
                    else
                    {
                        update_phase_lfo_channel(CH);
                    }
                }
                else
                {
                    slot1.phase += unchecked((uint)(slot1.Incr));
                    slot2.phase += unchecked((uint)(slot2.Incr));
                    slot3.phase += unchecked((uint)(slot3.Incr));
                    slot4.phase += unchecked((uint)(slot4.Incr));
                }
            }
        }
    }
}
