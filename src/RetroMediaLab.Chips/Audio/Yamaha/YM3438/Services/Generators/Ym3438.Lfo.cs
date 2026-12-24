
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_UpdateLFO(State chip)
    {
        unchecked
        {
            if (((unchecked((uint)(chip.lfo_quotient)) & LfoCycleMaskTable[(int)(chip.lfo_freq)]) == LfoCycleMaskTable[(int)(chip.lfo_freq)]))
            {
                chip.lfo_quotient = unchecked((byte)(0));
                chip.lfo_cnt++;
            }
            else
            {
                chip.lfo_quotient += chip.lfo_inc;
            }
            chip.lfo_cnt &= chip.lfo_en;
        }
    }
}
