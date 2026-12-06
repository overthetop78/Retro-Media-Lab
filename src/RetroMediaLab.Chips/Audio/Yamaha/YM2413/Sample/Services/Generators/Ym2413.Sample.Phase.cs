
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {

        private void AdvancePhase()
        {
            unchecked
            {
                foreach (ChannelState CH in ym2413.P_CH)
                {
                    foreach (OperatorState op in CH.SLOT)
                    {
                        if ((op.vib != 0))
                        {
                            byte block = default;
                            uint fnum_lfo = (8u * ((CH.block_fnum & 448u) >> 6));
                            uint block_fnum = (CH.block_fnum * 2u);
                            int lfo_fn_table_index_offset = unchecked((int)(lfo_pm_table[(int)((unchecked((uint)(LFO_PM)) + fnum_lfo))]));
                            if ((lfo_fn_table_index_offset != 0))
                            {
                                block_fnum += unchecked((uint)(lfo_fn_table_index_offset));
                                block = unchecked((byte)(((block_fnum & 7168u) >> 10)));
                                op.phase += ((((block_fnum & 1023u) << 12) >> (7 - unchecked((int)(block)))) * unchecked((uint)(op.mul)));
                            }
                            else
                            {
                                op.phase += op.freq;
                            }
                        }
                        else
                        {
                            op.phase += op.freq;
                        }
                    }
                }
            }
        }
    }
}
