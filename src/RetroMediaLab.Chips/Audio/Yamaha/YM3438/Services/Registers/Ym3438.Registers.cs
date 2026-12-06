
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_DoRegWrite(State chip)
    {
        unchecked
        {
            uint i = default;
            uint slot = (chip.cycles % unchecked((uint)(12)));
            uint address = default;
            uint channel = chip.channel;
            if ((chip.write_fm_data != 0))
            {
                if ((op_offset[(int)(slot)] == unchecked((uint)((unchecked((int)(chip.address)) & 263)))))
                {
                    if (((unchecked((int)(chip.address)) & 8) != 0))
                    {
                        slot += unchecked((uint)(12));
                    }
                    address = unchecked((uint)((unchecked((int)(chip.address)) & 240)));
                    switch (address)
                    {
                        case 48:
                            chip.multi[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 15)));
                            if ((!(chip.multi[(int)(slot)] != 0)))
                            {
                                chip.multi[(int)(slot)] = unchecked((byte)(1));
                            }
                            else
                            {
                                chip.multi[(int)(slot)] <<= 1;
                            }
                            chip.dt[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 4) & 7)));
                            break;
                        case 64:
                            chip.tl[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 127)));
                            break;
                        case 80:
                            chip.ar[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 31)));
                            chip.ks[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 6) & 3)));
                            break;
                        case 96:
                            chip.dr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 31)));
                            chip.am[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 7) & 1)));
                            break;
                        case 112:
                            chip.sr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 31)));
                            break;
                        case 128:
                            chip.rr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 15)));
                            chip.sl[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 4) & 15)));
                            chip.sl[(int)(slot)] |= unchecked((byte)(((unchecked((int)(chip.sl[(int)(slot)])) + 1) & 16)));
                            break;
                        case 144:
                            chip.ssg_eg[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & 15)));
                            break;
                        default:
                            break;
                    }
                }
                if ((ch_offset[(int)(channel)] == unchecked((uint)((unchecked((int)(chip.address)) & 259)))))
                {
                    address = unchecked((uint)((unchecked((int)(chip.address)) & 252)));
                    switch (address)
                    {
                        case 160:
                            chip.fnum[(int)(channel)] = unchecked((ushort)(((unchecked((int)(chip.data)) & 255) | ((unchecked((int)(chip.reg_a4)) & 7) << 8))));
                            chip.block[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.reg_a4)) >> 3) & 7)));
                            chip.kcode[(int)(channel)] = unchecked((byte)((unchecked((uint)((unchecked((int)(chip.block[(int)(channel)])) << 2))) | fn_note[(int)((unchecked((int)(chip.fnum[(int)(channel)])) >> 7))])));
                            break;
                        case 164:
                            chip.reg_a4 = unchecked((byte)((unchecked((int)(chip.data)) & 255)));
                            break;
                        case 168:
                            chip.fnum_3ch[(int)(channel)] = unchecked((ushort)(((unchecked((int)(chip.data)) & 255) | ((unchecked((int)(chip.reg_ac)) & 7) << 8))));
                            chip.block_3ch[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.reg_ac)) >> 3) & 7)));
                            chip.kcode_3ch[(int)(channel)] = unchecked((byte)((unchecked((uint)((unchecked((int)(chip.block_3ch[(int)(channel)])) << 2))) | fn_note[(int)((unchecked((int)(chip.fnum_3ch[(int)(channel)])) >> 7))])));
                            break;
                        case 172:
                            chip.reg_ac = unchecked((byte)((unchecked((int)(chip.data)) & 255)));
                            break;
                        case 176:
                            chip.connect[(int)(channel)] = unchecked((byte)((unchecked((int)(chip.data)) & 7)));
                            chip.fb[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 3) & 7)));
                            break;
                        case 180:
                            chip.pms[(int)(channel)] = unchecked((byte)((unchecked((int)(chip.data)) & 7)));
                            chip.ams[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 4) & 3)));
                            chip.pan_l[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 7) & 1)));
                            chip.pan_r[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 6) & 1)));
                            break;
                        default:
                            break;
                    }
                }
            }
            if (((chip.write_a_en != 0) || (chip.write_d_en != 0)))
            {
                if ((chip.write_a_en != 0))
                {
                    chip.write_fm_data = unchecked((byte)(0));
                }
                if (((chip.write_fm_address != 0) && (chip.write_d_en != 0)))
                {
                    chip.write_fm_data = unchecked((byte)(1));
                }
                if ((chip.write_a_en != 0))
                {
                    if (((unchecked((int)(chip.write_data)) & 240) != 0))
                    {
                        chip.address = chip.write_data;
                        chip.write_fm_address = unchecked((byte)(1));
                    }
                    else
                    {
                        chip.write_fm_address = unchecked((byte)(0));
                    }
                }
                if (((chip.write_d_en != 0) && ((unchecked((int)(chip.write_data)) & 256) == 0)))
                {
                    switch (chip.write_fm_mode_a)
                    {
                        case 33:
                            for (i = unchecked((uint)(0)); (i < unchecked((uint)(8))); i++)
                            {
                                chip.mode_test_21[(int)(i)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> unchecked((int)(i))) & 1)));
                            }
                            break;
                        case 34:
                            if ((((unchecked((int)(chip.write_data)) >> 3) & 1) != 0))
                            {
                                chip.lfo_en = unchecked((byte)(127));
                            }
                            else
                            {
                                chip.lfo_en = unchecked((byte)(0));
                            }
                            chip.lfo_freq = unchecked((byte)((unchecked((int)(chip.write_data)) & 7)));
                            break;
                        case 36:
                            chip.timer_a_reg &= unchecked((ushort)(3));
                            chip.timer_a_reg |= unchecked((ushort)(((unchecked((int)(chip.write_data)) & 255) << 2)));
                            break;
                        case 37:
                            chip.timer_a_reg &= unchecked((ushort)(1020));
                            chip.timer_a_reg |= unchecked((ushort)((unchecked((int)(chip.write_data)) & 3)));
                            break;
                        case 38:
                            chip.timer_b_reg = unchecked((ushort)((unchecked((int)(chip.write_data)) & 255)));
                            break;
                        case 39:
                            chip.mode_ch3 = unchecked((byte)(((unchecked((int)(chip.write_data)) & 192) >> 6)));
                            chip.mode_csm = ((unchecked((int)(chip.mode_ch3)) == 2) ? (byte)1 : (byte)0);
                            chip.timer_a_load = unchecked((byte)((unchecked((int)(chip.write_data)) & 1)));
                            chip.timer_a_enable = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 2) & 1)));
                            chip.timer_a_reset = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 4) & 1)));
                            chip.timer_b_load = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 1) & 1)));
                            chip.timer_b_enable = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 3) & 1)));
                            chip.timer_b_reset = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 5) & 1)));
                            break;
                        case 40:
                            for (i = unchecked((uint)(0)); (i < unchecked((uint)(4))); i++)
                            {
                                chip.mode_kon_operator[(int)(i)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> unchecked((int)((unchecked((uint)(4)) + i)))) & 1)));
                            }
                            if (((unchecked((int)(chip.write_data)) & 3) == 3))
                            {
                                chip.mode_kon_channel = unchecked((byte)(255));
                            }
                            else
                            {
                                chip.mode_kon_channel = unchecked((byte)(((unchecked((int)(chip.write_data)) & 3) + (((unchecked((int)(chip.write_data)) >> 2) & 1) * 3))));
                            }
                            break;
                        case 42:
                            chip.dacdata &= unchecked((short)(1));
                            chip.dacdata |= unchecked((short)(((unchecked((int)(chip.write_data)) ^ 128) << 1)));
                            break;
                        case 43:
                            chip.dacen = unchecked((byte)((unchecked((int)(chip.write_data)) >> 7)));
                            break;
                        case 44:
                            for (i = unchecked((uint)(0)); (i < unchecked((uint)(8))); i++)
                            {
                                chip.mode_test_2c[(int)(i)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> unchecked((int)(i))) & 1)));
                            }
                            chip.dacdata &= unchecked((short)(510));
                            chip.dacdata |= unchecked((short)(chip.mode_test_2c[(int)(3)]));
                            chip.eg_custom_timer = (((!(chip.mode_test_2c[(int)(7)] != 0)) && (chip.mode_test_2c[(int)(6)] != 0)) ? (byte)1 : (byte)0);
                            break;
                        default:
                            break;
                    }
                }
                if ((chip.write_a_en != 0))
                {
                    chip.write_fm_mode_a = unchecked((ushort)((unchecked((int)(chip.write_data)) & 511)));
                }
            }
            if ((chip.write_fm_data != 0))
            {
                chip.data = unchecked((byte)((unchecked((int)(chip.write_data)) & 255)));
            }
        }
    }
}
