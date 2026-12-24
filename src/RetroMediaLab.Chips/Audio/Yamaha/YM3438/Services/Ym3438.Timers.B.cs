
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_DoTimerB(State chip)
    {
        unchecked
        {
            ushort time = default;
            byte load = default;
            load = chip.timer_b_overflow;
            if ((chip.cycles == TimerLatchCycle))
            {
                load |= (((!(chip.timer_b_load_lock != 0)) && (chip.timer_b_load != 0)) ? (byte)1 : (byte)0);
                chip.timer_b_load_lock = chip.timer_b_load;
            }
            if ((chip.timer_b_load_latch != 0))
            {
                time = chip.timer_b_reg;
            }
            else
            {
                time = chip.timer_b_cnt;
            }
            chip.timer_b_load_latch = load;
            if ((chip.cycles == TimerTickCycle))
            {
                chip.timer_b_subcnt++;
            }
            if ((((unchecked((int)(chip.timer_b_subcnt)) == TimerBPrescalerPeriod) && (chip.timer_b_load_lock != 0)) || (chip.mode_test_21[ForcedTimerClockTestBit] != 0)))
            {
                time++;
            }
            chip.timer_b_subcnt &= unchecked((byte)(TimerBPrescalerMask));
            if ((chip.timer_b_reset != 0))
            {
                chip.timer_b_reset = unchecked((byte)(0));
                chip.timer_b_overflow_flag = unchecked((byte)(0));
            }
            else
            {
                chip.timer_b_overflow_flag |= unchecked((byte)((unchecked((int)(chip.timer_b_overflow)) & unchecked((int)(chip.timer_b_enable)))));
            }
            chip.timer_b_overflow = unchecked((byte)((unchecked((int)(time)) >> TimerBCounterBits)));
            chip.timer_b_cnt = unchecked((ushort)((unchecked((int)(time)) & TimerBCounterMask)));
        }
    }
}
