
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public uint ReadIrqPin()
    {
        return unchecked((uint)((int)_state.timer_a_overflow_flag | (int)_state.timer_b_overflow_flag));
    }
}
