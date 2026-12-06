
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_ChOutput(State chip)
    {
        unchecked
        {
            uint cycles = chip.cycles;
            uint slot = chip.cycles;
            uint channel = chip.channel;
            uint test_dac = unchecked((uint)(chip.mode_test_2c[(int)(5)]));
            short @out = default;
            short sign = default;
            uint out_en = default;
            chip.ch_read = chip.ch_lock;
            if ((slot < unchecked((uint)(12))))
            {
                channel++;
            }
            if (((cycles & unchecked((uint)(3))) == unchecked((uint)(0))))
            {
                if ((!(test_dac != 0)))
                {
                    chip.ch_lock = chip.ch_out[(int)(channel)];
                }
                chip.ch_lock_l = chip.pan_l[(int)(channel)];
                chip.ch_lock_r = chip.pan_r[(int)(channel)];
            }
            if (((((cycles >> 2) == unchecked((uint)(1))) && (chip.dacen != 0)) || (test_dac != 0)))
            {
                @out = chip.dacdata;
                @out = unchecked((short)(((unchecked((uint)(@out)) & ((1u << 8) - 1u)) - (unchecked((uint)(@out)) & (1u << 8)))));
            }
            else
            {
                @out = chip.ch_lock;
            }
            chip.mol = unchecked((short)(0));
            chip.mor = unchecked((short)(0));
            if (((chip_type & unchecked((uint)(1))) != 0))
            {
                out_en = ((((cycles & unchecked((uint)(3))) == unchecked((uint)(3))) || (test_dac != 0)) ? (uint)1 : (uint)0);
                sign = unchecked((short)((unchecked((int)(@out)) >> 8)));
                if ((unchecked((int)(@out)) >= 0))
                {
                    @out++;
                    sign++;
                }
                if (((chip.ch_lock_l != 0) && (out_en != 0)))
                {
                    chip.mol = @out;
                }
                else
                {
                    chip.mol = sign;
                }
                if (((chip.ch_lock_r != 0) && (out_en != 0)))
                {
                    chip.mor = @out;
                }
                else
                {
                    chip.mor = sign;
                }
                chip.mol *= unchecked((short)(3));
                chip.mor *= unchecked((short)(3));
            }
            else
            {
                out_en = ((((cycles & unchecked((uint)(3))) != unchecked((uint)(0))) || (test_dac != 0)) ? (uint)1 : (uint)0);
                if (((chip.ch_lock_l != 0) && (out_en != 0)))
                {
                    chip.mol = @out;
                }
                if (((chip.ch_lock_r != 0) && (out_en != 0)))
                {
                    chip.mor = @out;
                }
            }
        }
    }
}
