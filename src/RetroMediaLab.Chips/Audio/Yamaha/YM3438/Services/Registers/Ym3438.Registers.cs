
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_DoRegWrite(State chip)
    {
        unchecked
        {
            uint i = default;
            uint slot = (chip.cycles % OperatorRegisterHalfCount);
            uint address = default;
            uint channel = chip.channel;
            if ((chip.write_fm_data != 0))
            {
                if ((OperatorRegisterOffsetTable[(int)(slot)] == unchecked((uint)((unchecked((int)(chip.address)) & OperatorAddressMatchMask)))))
                {
                    if (((unchecked((int)(chip.address)) & OperatorSecondHalfBit) != 0))
                    {
                        slot += OperatorRegisterHalfCount;
                    }
                    address = unchecked((uint)((unchecked((int)(chip.address)) & OperatorGroupMask)));
                    switch (address)
                    {
                        case DetuneMultiplierRegister:
                            chip.multi[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterNibbleMask)));
                            if ((!(chip.multi[(int)(slot)] != 0)))
                            {
                                chip.multi[(int)(slot)] = unchecked((byte)(1));
                            }
                            else
                            {
                                chip.multi[(int)(slot)] <<= 1;
                            }
                            chip.dt[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> RegisterNibbleShift) & RegisterThreeBitMask)));
                            break;
                        case TotalLevelRegister:
                            chip.tl[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterSevenBitMask)));
                            break;
                        case AttackRateRegister:
                            chip.ar[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterFiveBitMask)));
                            chip.ks[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 6) & RegisterTwoBitMask)));
                            break;
                        case DecayRateRegister:
                            chip.dr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterFiveBitMask)));
                            chip.am[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 7) & 1)));
                            break;
                        case SustainRateRegister:
                            chip.sr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterFiveBitMask)));
                            break;
                        case ReleaseRateRegister:
                            chip.rr[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterNibbleMask)));
                            chip.sl[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.data)) >> RegisterNibbleShift) & RegisterNibbleMask)));
                            chip.sl[(int)(slot)] |= unchecked((byte)(((unchecked((int)(chip.sl[(int)(slot)])) + 1) & 16)));
                            break;
                        case SsgEnvelopeRegister:
                            chip.ssg_eg[(int)(slot)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterNibbleMask)));
                            break;
                        default:
                            break;
                    }
                }
                if ((ChannelRegisterOffsetTable[(int)(channel)] == unchecked((uint)((unchecked((int)(chip.address)) & ChannelAddressMatchMask)))))
                {
                    address = unchecked((uint)((unchecked((int)(chip.address)) & ChannelGroupMask)));
                    switch (address)
                    {
                        case FrequencyLowRegister:
                            chip.fnum[(int)(channel)] = unchecked((ushort)(((unchecked((int)(chip.data)) & RegisterByteMask) | ((unchecked((int)(chip.reg_a4)) & RegisterThreeBitMask) << FrequencyHighShift))));
                            chip.block[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.reg_a4)) >> FrequencyBlockShift) & RegisterThreeBitMask)));
                            chip.kcode[(int)(channel)] = unchecked((byte)((unchecked((uint)((unchecked((int)(chip.block[(int)(channel)])) << KeyCodeBlockShift))) | FrequencyKeyCodeTable[(int)((unchecked((int)(chip.fnum[(int)(channel)])) >> FrequencyNoteShift))])));
                            break;
                        case FrequencyHighRegister:
                            chip.reg_a4 = unchecked((byte)((unchecked((int)(chip.data)) & RegisterByteMask)));
                            break;
                        case SpecialFrequencyLowRegister:
                            chip.fnum_3ch[(int)(channel)] = unchecked((ushort)(((unchecked((int)(chip.data)) & RegisterByteMask) | ((unchecked((int)(chip.reg_ac)) & RegisterThreeBitMask) << FrequencyHighShift))));
                            chip.block_3ch[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.reg_ac)) >> FrequencyBlockShift) & RegisterThreeBitMask)));
                            chip.kcode_3ch[(int)(channel)] = unchecked((byte)((unchecked((uint)((unchecked((int)(chip.block_3ch[(int)(channel)])) << KeyCodeBlockShift))) | FrequencyKeyCodeTable[(int)((unchecked((int)(chip.fnum_3ch[(int)(channel)])) >> FrequencyNoteShift))])));
                            break;
                        case SpecialFrequencyHighRegister:
                            chip.reg_ac = unchecked((byte)((unchecked((int)(chip.data)) & RegisterByteMask)));
                            break;
                        case AlgorithmRegister:
                            chip.connect[(int)(channel)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterThreeBitMask)));
                            chip.fb[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> 3) & RegisterThreeBitMask)));
                            break;
                        case PanningRegister:
                            chip.pms[(int)(channel)] = unchecked((byte)((unchecked((int)(chip.data)) & RegisterThreeBitMask)));
                            chip.ams[(int)(channel)] = unchecked((byte)(((unchecked((int)(chip.data)) >> RegisterNibbleShift) & RegisterTwoBitMask)));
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
                    if (((unchecked((int)(chip.write_data)) & OperatorGroupMask) != 0))
                    {
                        chip.address = chip.write_data;
                        chip.write_fm_address = unchecked((byte)(1));
                    }
                    else
                    {
                        chip.write_fm_address = unchecked((byte)(0));
                    }
                }
                if (((chip.write_d_en != 0) && ((unchecked((int)(chip.write_data)) & RegisterBankBit) == 0)))
                {
                    switch (chip.write_fm_mode_a)
                    {
                        case Test21Register:
                            for (i = unchecked((uint)(0)); (i < TestRegisterBitCount); i++)
                            {
                                chip.mode_test_21[(int)(i)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> unchecked((int)(i))) & 1)));
                            }
                            break;
                        case LfoRegister:
                            if ((((unchecked((int)(chip.write_data)) >> LfoEnableShift) & 1) != 0))
                            {
                                chip.lfo_en = unchecked((byte)(RegisterSevenBitMask));
                            }
                            else
                            {
                                chip.lfo_en = unchecked((byte)(0));
                            }
                            chip.lfo_freq = unchecked((byte)((unchecked((int)(chip.write_data)) & RegisterThreeBitMask)));
                            break;
                        case TimerAHighRegister:
                            chip.timer_a_reg &= unchecked((ushort)(RegisterTwoBitMask));
                            chip.timer_a_reg |= unchecked((ushort)(((unchecked((int)(chip.write_data)) & RegisterByteMask) << TimerAHighShift)));
                            break;
                        case TimerALowRegister:
                            chip.timer_a_reg &= unchecked((ushort)(TimerAHighMask));
                            chip.timer_a_reg |= unchecked((ushort)((unchecked((int)(chip.write_data)) & RegisterTwoBitMask)));
                            break;
                        case TimerBRegister:
                            chip.timer_b_reg = unchecked((ushort)((unchecked((int)(chip.write_data)) & RegisterByteMask)));
                            break;
                        case TimerControlRegister:
                            chip.mode_ch3 = unchecked((byte)(((unchecked((int)(chip.write_data)) & SpecialModeMask) >> SpecialModeShift)));
                            chip.mode_csm = ((unchecked((int)(chip.mode_ch3)) == CsmModeCode) ? (byte)1 : (byte)0);
                            chip.timer_a_load = unchecked((byte)((unchecked((int)(chip.write_data)) & 1)));
                            chip.timer_a_enable = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 2) & 1)));
                            chip.timer_a_reset = unchecked((byte)(((unchecked((int)(chip.write_data)) >> RegisterNibbleShift) & 1)));
                            chip.timer_b_load = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 1) & 1)));
                            chip.timer_b_enable = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 3) & 1)));
                            chip.timer_b_reset = unchecked((byte)(((unchecked((int)(chip.write_data)) >> 5) & 1)));
                            break;
                        case KeyControlRegister:
                            for (i = unchecked((uint)(0)); (i < KeyOperatorBitShift); i++)
                            {
                                chip.mode_kon_operator[(int)(i)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> unchecked((int)((KeyOperatorBitShift + i)))) & 1)));
                            }
                            if (((unchecked((int)(chip.write_data)) & RegisterTwoBitMask) == RegisterTwoBitMask))
                            {
                                chip.mode_kon_channel = KeyChannelUnavailable;
                            }
                            else
                            {
                                chip.mode_kon_channel = unchecked((byte)(((unchecked((int)(chip.write_data)) & RegisterTwoBitMask) + (((unchecked((int)(chip.write_data)) >> KeyChannelBankShift) & 1) * ChannelBankSize))));
                            }
                            break;
                        case DacDataRegister:
                            chip.dacdata &= unchecked((short)(1));
                            chip.dacdata |= unchecked((short)(((unchecked((int)(chip.write_data)) ^ DacSignToggleBit) << DacDataShift)));
                            break;
                        case DacEnableRegister:
                            chip.dacen = unchecked((byte)((unchecked((int)(chip.write_data)) >> DacEnableShift)));
                            break;
                        case Test2CRegister:
                            for (i = unchecked((uint)(0)); (i < TestRegisterBitCount); i++)
                            {
                                chip.mode_test_2c[(int)(i)] = unchecked((byte)(((unchecked((int)(chip.write_data)) >> unchecked((int)(i))) & 1)));
                            }
                            chip.dacdata &= unchecked((short)(DacHighBitsMask));
                            chip.dacdata |= unchecked((short)(chip.mode_test_2c[TestDacLowBit]));
                            chip.eg_custom_timer = (((!(chip.mode_test_2c[TestPinDirectionBit] != 0)) && (chip.mode_test_2c[TestEnvelopeClockBit] != 0)) ? (byte)1 : (byte)0);
                            break;
                        default:
                            break;
                    }
                }
                if ((chip.write_a_en != 0))
                {
                    chip.write_fm_mode_a = unchecked((ushort)((unchecked((int)(chip.write_data)) & RegisterWordMask)));
                }
            }
            if ((chip.write_fm_data != 0))
            {
                chip.data = unchecked((byte)((unchecked((int)(chip.write_data)) & RegisterByteMask)));
            }
        }
    }
}
