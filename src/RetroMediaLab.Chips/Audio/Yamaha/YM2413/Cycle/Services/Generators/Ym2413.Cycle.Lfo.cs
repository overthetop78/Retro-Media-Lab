
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void OPLL_DoLFO(State chip)
        {
            unchecked
            {
                byte vib_step = default;
                byte am_inc = 0;
                byte am_bit = default;
                if ((chip.cycles == 17u))
                {
                    vib_step = unchecked((byte)((((unchecked((int)(chip.lfo_counter)) & 1023) + 1) >> 10)));
                    chip.lfo_am_step = unchecked((byte)((((unchecked((int)(chip.lfo_counter)) & 63) + 1) >> 6)));
                    vib_step |= unchecked((byte)(((unchecked((int)(chip.testmode)) >> 3) & 1)));
                    chip.lfo_vib_counter += vib_step;
                    chip.lfo_vib_counter &= 7;
                    chip.lfo_counter++;
                }
                if ((((chip.lfo_am_step != 0) || ((unchecked((int)(chip.testmode)) & 8) != 0)) && (chip.cycles < 9u)))
                {
                    am_inc = unchecked((byte)((unchecked((int)(chip.lfo_am_dir)) | ((chip.cycles == 0u) ? (int)1 : (int)0))));
                }
                if ((chip.cycles >= 9u))
                {
                    chip.lfo_am_car = 0;
                }
                if ((chip.cycles == 0u))
                {
                    if (((chip.lfo_am_dir != 0) && ((unchecked((int)(chip.lfo_am_counter)) & 127) == 0)))
                    {
                        chip.lfo_am_dir = 0;
                    }
                    else if (((!(chip.lfo_am_dir != 0)) && ((unchecked((int)(chip.lfo_am_counter)) & 105) == 105)))
                    {
                        chip.lfo_am_dir = 1;
                    }
                }
                am_bit = unchecked((byte)((unchecked((int)(chip.lfo_am_counter)) & 1)));
                am_bit += unchecked((byte)((unchecked((int)(am_inc)) + unchecked((int)(chip.lfo_am_car)))));
                chip.lfo_am_car = unchecked((byte)((unchecked((int)(am_bit)) >> 1)));
                am_bit &= 1;
                chip.lfo_am_counter = unchecked((ushort)(((unchecked((int)(am_bit)) << 8) | (unchecked((int)(chip.lfo_am_counter)) >> 1))));
                if (((unchecked((int)(chip.testmode)) & 2) != 0))
                {
                    chip.lfo_vib_counter = 0;
                    chip.lfo_counter = 0;
                    chip.lfo_am_dir = 0;
                    chip.lfo_am_counter &= 255;
                }
            }
        }
    }
}
