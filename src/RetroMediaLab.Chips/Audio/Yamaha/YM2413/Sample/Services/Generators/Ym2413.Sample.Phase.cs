using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Sample
{

    private void AdvancePhase()
    {
        unchecked
        {
            ChannelState CH = default;
            OperatorState op = default;
            uint i = default;
            for (i = unchecked((uint)(0)); (i < unchecked((uint)((9 * 2)))); i++) {
            CH = ym2413.P_CH[(int)((i / unchecked((uint)(2))))];
            op = CH.SLOT[(int)((i & unchecked((uint)(1))))];
            if ((op.vib != 0)) {
            byte block = default;
            uint fnum_lfo = (unchecked((uint)(8)) * ((CH.block_fnum & unchecked((uint)(448))) >> 6));
            uint block_fnum = (CH.block_fnum * unchecked((uint)(2)));
            int lfo_fn_table_index_offset = unchecked((int)(lfo_pm_table[(int)((unchecked((uint)(LFO_PM)) + fnum_lfo))]));
            if ((lfo_fn_table_index_offset != 0)) {
            block_fnum += unchecked((uint)(lfo_fn_table_index_offset));
            block = unchecked((byte)(((block_fnum & unchecked((uint)(7168))) >> 10)));
            op.phase += ((fn_tab[(int)((block_fnum & unchecked((uint)(1023))))] >> (7 - unchecked((int)(block)))) * unchecked((uint)(op.mul)));
            } else {
            op.phase += op.freq;
            }
            } else {
            op.phase += op.freq;
            }
            }
        }
    }
}
}
