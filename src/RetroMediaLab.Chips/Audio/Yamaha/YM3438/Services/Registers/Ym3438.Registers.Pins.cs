
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_SetTestPin(State chip, uint value)
    {
        unchecked
        {
            chip.pin_test_in = unchecked((byte)((value & unchecked((uint)(1)))));
        }
    }

    private uint OPN2_ReadTestPin(State chip)
    {
        unchecked
        {
            if ((!(chip.mode_test_2c[(int)(7)] != 0)))
            {
                return unchecked((uint)(0));
            }
            return ((chip.cycles == unchecked((uint)(23))) ? (uint)1 : (uint)0);
        }
    }

    private uint OPN2_ReadIRQPin(State chip)
    {
        unchecked
        {
            return unchecked((uint)((unchecked((int)(chip.timer_a_overflow_flag)) | unchecked((int)(chip.timer_b_overflow_flag)))));
        }
    }
}
