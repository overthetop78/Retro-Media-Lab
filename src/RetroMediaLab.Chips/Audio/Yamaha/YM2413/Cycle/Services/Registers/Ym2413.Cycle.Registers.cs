
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {

        private void ApplyModeRegisterWrite(State chip)
        {
            unchecked
            {
                byte slot = default;
                if ((((unchecked((int)(chip.write_mode_address)) & ModeAddressValidMask) != 0) && (chip.write_d_en != 0)))
                {
                    slot = unchecked((byte)((unchecked((int)(chip.write_mode_address)) & 1)));
                    switch ((unchecked((int)(chip.write_mode_address)) & RegisterIndexMask))
                    {
                        case 0:
                        case 1:
                            chip.patch.multi[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.write_data)) & 15)));
                            chip.patch.ksr[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 4) & 1)));
                            chip.patch.et[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 5) & 1)));
                            chip.patch.vib[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 6) & 1)));
                            chip.patch.am[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 7) & 1)));
                            break;
                        case 2:
                            chip.patch.ksl[0] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 6) & 3)));
                            chip.patch.tl = unchecked((byte)((unchecked((int)(chip.write_data)) & 63)));
                            break;
                        case 3:
                            chip.patch.ksl[1] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 6) & 3)));
                            chip.patch.dc = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 4) & 1)));
                            chip.patch.dm = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 3) & 1)));
                            chip.patch.fb = unchecked((byte)((unchecked((int)(chip.write_data)) & 7)));
                            break;
                        case 4:
                        case 5:
                            chip.patch.dr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.write_data)) & 15)));
                            chip.patch.ar[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 4) & 15)));
                            break;
                        case 6:
                        case 7:
                            chip.patch.rr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.write_data)) & 15)));
                            chip.patch.sl[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 4) & 15)));
                            break;
                        case RhythmControlRegister:
                            chip.rhythm = unchecked((byte)((unchecked((int)(chip.write_data)) & 63)));
                            if ((chip.chip_type == Ds1001))
                            {
                                chip.rhythm |= 32;
                            }
                            chip.rm_enable = unchecked((sbyte)(((unchecked((int)(chip.rm_enable)) & 127) | ((unchecked((int)(chip.rhythm)) << 2) & 128))));
                            break;
                        case TestModeRegister:
                            chip.testmode = unchecked((byte)((unchecked((int)(chip.write_data)) & 15)));
                            break;
                    }
                }
            }
        }
        private void ApplyChannelRegisterWrite(State chip)
        {
            unchecked
            {
                uint channel = default;
                if ((chip.write_a_en != 0))
                {
                    if (((unchecked((int)(chip.write_data)) & FmAddressRejectMask) == 0))
                    {
                        chip.write_fm_address = 1;
                        chip.address = chip.write_data;
                    }
                    else
                    {
                        chip.write_fm_address = 0;
                    }
                }
                if (((chip.write_fm_address != 0) && (chip.write_d_en != 0)))
                {
                    chip.data = chip.write_data;
                }
                if (((chip.write_fm_data != 0) && (!(chip.write_a_en != 0))))
                {
                    if (((unchecked((uint)((unchecked((int)(chip.address)) & RegisterIndexMask))) == chip.cycles) && (chip.cycles < 16u)))
                    {
                        channel = (chip.cycles % FmChannelCount);
                        switch ((unchecked((int)(chip.address)) & RegisterGroupMask))
                        {
                            case FrequencyLowGroup:
                                chip.fnum[(int)(channel)] = unchecked((ushort)(((unchecked((int)(chip.fnum[(int)(channel)])) & 256) | unchecked((int)(chip.data)))));
                                break;
                            case FrequencyHighGroup:
                                chip.fnum[(int)(channel)] = unchecked((ushort)(((unchecked((int)(chip.fnum[(int)(channel)])) & 255) | ((unchecked((int)(chip.data)) & 1) << 8))));
                                chip.block[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 1) & 7)));
                                chip.kon[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 4) & 1)));
                                chip.son[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 5) & 1)));
                                break;
                            case InstrumentVolumeGroup:
                                chip.vol[(int)(channel)] = unchecked((byte)((unchecked((int)(chip.data)) & 15)));
                                chip.inst[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 4) & 15)));
                                break;
                        }
                    }
                }
                if ((chip.write_a_en != 0))
                {
                    chip.write_fm_data = 0;
                }
                if (((chip.write_fm_address != 0) && (chip.write_d_en != 0)))
                {
                    chip.write_fm_data = 1;
                }
                if ((chip.write_a_en != 0))
                {
                    if (((unchecked((int)(chip.write_data)) & RegisterGroupMask) == 0))
                    {
                        chip.write_mode_address = unchecked((byte)((ModeAddressValidMask | (unchecked((int)(chip.write_data)) & RegisterIndexMask))));
                    }
                    else
                    {
                        chip.write_mode_address = 0;
                    }
                }
            }
        }

    }
}
