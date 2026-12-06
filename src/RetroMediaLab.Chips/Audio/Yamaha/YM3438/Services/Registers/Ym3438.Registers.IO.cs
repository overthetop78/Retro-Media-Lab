
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_DoIO(State chip)
    {
        unchecked
        {
            chip.write_a_en = (((unchecked((int)(chip.write_a)) & 3) == 1) ? (byte)1 : (byte)0);
            chip.write_d_en = (((unchecked((int)(chip.write_d)) & 3) == 1) ? (byte)1 : (byte)0);
            chip.write_a <<= 1;
            chip.write_d <<= 1;
            chip.busy = chip.write_busy;
            chip.write_busy_cnt += chip.write_busy;
            chip.write_busy = ((((chip.write_busy != 0) && (!((unchecked((int)(chip.write_busy_cnt)) >> 5) != 0))) || (chip.write_d_en != 0)) ? (byte)1 : (byte)0);
            chip.write_busy_cnt &= unchecked((byte)(31));
        }
    }

    private void OPN2_Write(State chip, uint port, byte data)
    {
        unchecked
        {
            port &= unchecked((uint)(3));
            chip.write_data = unchecked((ushort)((((port << 7) & unchecked((uint)(256))) | unchecked((uint)(data)))));
            if (((port & unchecked((uint)(1))) != 0))
            {
                chip.write_d |= unchecked((byte)(1));
            }
            else
            {
                chip.write_a |= unchecked((byte)(1));
            }
        }
    }

    private byte OPN2_Read(State chip, uint port)
    {
        unchecked
        {
            if ((((port & unchecked((uint)(3))) == unchecked((uint)(0))) || ((chip_type & unchecked((uint)(2))) != 0)))
            {
                if ((chip.mode_test_21[(int)(6)] != 0))
                {
                    uint slot = ((chip.cycles + unchecked((uint)(18))) % unchecked((uint)(24)));
                    ushort testdata = unchecked((ushort)((((chip.pg_read & unchecked((uint)(1))) << 15) | ((chip.eg_read[(int)(chip.mode_test_21[(int)(0)])] & unchecked((uint)(1))) << 14))));
                    if ((chip.mode_test_2c[(int)(4)] != 0))
                    {
                        testdata |= unchecked((ushort)((unchecked((int)(chip.ch_read)) & 511)));
                    }
                    else
                    {
                        testdata |= unchecked((ushort)((unchecked((int)(chip.fm_out[(int)(slot)])) & 16383)));
                    }
                    if ((chip.mode_test_21[(int)(7)] != 0))
                    {
                        chip.status = unchecked((byte)((unchecked((int)(testdata)) & 255)));
                    }
                    else
                    {
                        chip.status = unchecked((byte)((unchecked((int)(testdata)) >> 8)));
                    }
                }
                else
                {
                    chip.status = unchecked((byte)((((unchecked((int)(chip.busy)) << 7) | (unchecked((int)(chip.timer_b_overflow_flag)) << 1)) | unchecked((int)(chip.timer_a_overflow_flag)))));
                }
                if (((chip_type & unchecked((uint)(1))) != 0))
                {
                    chip.status_time = unchecked((uint)(300000));
                }
                else
                {
                    chip.status_time = unchecked((uint)(40000000));
                }
            }
            if ((chip.status_time != 0))
            {
                return chip.status;
            }
            return unchecked((byte)(0));
        }
    }
}
