
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_DoTimerA(State chip)
    {
        unchecked
        {
            ushort time = default;
            byte load = default;
            load = chip.timer_a_overflow;
            if ((chip.cycles == TimerLatchCycle))
            {
                load |= (((!(chip.timer_a_load_lock != 0)) && (chip.timer_a_load != 0)) ? (byte)1 : (byte)0);
                chip.timer_a_load_lock = chip.timer_a_load;
                if ((chip.mode_csm != 0))
                {
                    chip.mode_kon_csm = load;
                }
                else
                {
                    chip.mode_kon_csm = unchecked((byte)(0));
                }
            }
            if ((chip.timer_a_load_latch != 0))
            {
                time = chip.timer_a_reg;
            }
            else
            {
                time = chip.timer_a_cnt;
            }
            chip.timer_a_load_latch = load;
            if ((((chip.cycles == TimerTickCycle) && (chip.timer_a_load_lock != 0)) || (chip.mode_test_21[ForcedTimerClockTestBit] != 0)))
            {
                time++;
            }
            if ((chip.timer_a_reset != 0))
            {
                chip.timer_a_reset = unchecked((byte)(0));
                chip.timer_a_overflow_flag = unchecked((byte)(0));
            }
            else
            {
                chip.timer_a_overflow_flag |= unchecked((byte)((unchecked((int)(chip.timer_a_overflow)) & unchecked((int)(chip.timer_a_enable)))));
            }
            chip.timer_a_overflow = unchecked((byte)((unchecked((int)(time)) >> TimerACounterBits)));
            chip.timer_a_cnt = unchecked((ushort)((unchecked((int)(time)) & TimerACounterMask)));
        }
    }
}
