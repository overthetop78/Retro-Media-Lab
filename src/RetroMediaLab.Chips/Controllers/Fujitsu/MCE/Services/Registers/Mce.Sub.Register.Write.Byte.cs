namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteSubByte(uint address, uint data)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
            {
                if ((address & 1) != 0)
                    _bus.WritePcm((address >> 1) & PcmAddressMask, unchecked((byte)data), unchecked((uint)SubCycles));
                else
                    _bus.WriteSubUnusedByte(address, data);
                return;
            }

            switch ((address & unchecked((uint)(511))))
            {
                case 0:
                {
                    _registers[((6 >> 1))].High = unchecked((byte)(data));
                    return;
                }

                case 1:
                {
                    if ((!((data & unchecked((uint)(1))) != 0)))
                    {
                        _bus.ResetSystem();
                    }

                    return;
                }

                case 3:
                case 2:
                {
                    _bus.SynchronizeSubPolling(unchecked((uint)((1 << 3))));
                    if ((((data ^ unchecked((uint)(_registers[((3 >> 1))].Low))) & unchecked((uint)(5))) != 0))
                    {
                        if (((data & unchecked((uint)(4))) != 0))
                        {
                            if ((!((unchecked((int)(_registers[((3 >> 1))].Low)) & 4) != 0)))
                            {
                                SwitchWordRam(unchecked((byte)(4)));
                            }

                            if (((data & unchecked((uint)(1))) != 0))
                            {
                                _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamBank1);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.MainCellRamBank1);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.SubDotRamBank0);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamBank0);
                                PendingDmna = unchecked((byte)(0));
                            }
                            else
                            {
                                _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamBank0);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.MainCellRamBank0);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.SubDotRamBank1);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamBank1);
                            }

                            _registers[((2 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Low)) & (~31)))) | (data & unchecked((uint)(29))))));
                            return;
                        }
                        else
                        {
                            if (((unchecked((int)(_registers[((2 >> 1))].Low)) & 4) != 0))
                            {
                                SwitchWordRam(unchecked((byte)(0)));
                                data |= unchecked((uint)(((~unchecked((int)(PendingDmna))) & 1)));
                                if ((!((data & unchecked((uint)(1))) != 0)))
                                {
                                    _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamOpenBus);
                                    _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam2MDirect);
                                    data |= unchecked((uint)(2));
                                    _registers[((2 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Low)) & (~31)))) | (data & unchecked((uint)(31))))));
                                    return;
                                }
                            }

                            if (((data & unchecked((uint)(1))) != 0))
                            {
                                if (((unchecked((int)(_registers[((88 >> 1))].High)) & 128) != 0))
                                {
                                    UpdateGraphics(SubCycles);
                                }

                                _bus.SuspendWordRamDma();
                                PendingDmna = unchecked((byte)(0));
                                _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRam2MDirect);
                                _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamWait);
                                _registers[((2 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Low)) & (~31)))) | (data & unchecked((uint)(29))))));
                                return;
                            }
                        }
                    }

                    _registers[((2 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Low)) & (~28)))) | (data & unchecked((uint)(28))))));
                    return;
                }

                case 4:
                {
                    _registers[((4 >> 1))].High = unchecked((byte)((data & unchecked((uint)(7)))));
                    if ((_bus.HasCdcDma))
                    {
                        _bus.UpdateCdcDma(unchecked((uint)(SubCycles)));
                    }

                    _bus.InitializeCdcDma();
                    _registers[((10 >> 1))].Word = unchecked((ushort)(0));
                    return;
                }

                case 5:
                {
                    _registers[((4 >> 1))].Low = unchecked((byte)((data & unchecked((uint)(_bus.CdcAddressMask)))));
                    return;
                }

                case 7:
                {
                    _bus.WriteCdcRegister(unchecked((byte)(data)));
                    return;
                }

                case 15:
                case 14:
                {
                    _bus.SynchronizeSubPolling(unchecked((uint)((1 << 15))));
                    _registers[((15 >> 1))].Low = unchecked((byte)(data));
                    return;
                }

                case 49:
                case 48:
                {
                    if ((data != 0))
                    {
                        Timer = unchecked((int)(((data + unchecked((uint)(1))) * unchecked((uint)((384 * 4))))));
                        Timer += unchecked((int)((unchecked((uint)(SubCycles)) - ElapsedCycles)));
                    }
                    else
                    {
                        Timer = 0;
                    }

                    _registers[((48 >> 1))].Low = unchecked((byte)(data));
                    return;
                }

                case 51:
                {
                    _registers[((50 >> 1))].Low = unchecked((byte)(data));
                    _registers[(0)].High = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[(0)].High)) & 127))) | ((data & unchecked((uint)(4))) << 5))));
                    PendingInterrupts &= unchecked((byte)((unchecked((uint)(253)) | (data & unchecked((uint)(2))))));
                    UpdateSubIrq(((unchecked((uint)(PendingInterrupts)) & data) >> 1));
                    return;
                }

                case 77:
                case 76:
                {
                    _registers[((76 >> 1))].Low = unchecked((byte)(data));
                    break;
                }

                default:
                {
                    ushort reg_16 = unchecked((ushort)((address & unchecked((uint)(510)))));
                    if (((unchecked((int)(reg_16)) >= 32) && (unchecked((int)(reg_16)) <= 47)))
                    {
                        _bus.SynchronizeSubPolling(unchecked((uint)((1 << unchecked((int)(((address - unchecked((uint)(16))) & unchecked((uint)(31)))))))));
                    }
                    else if (((unchecked((int)(reg_16)) >= 16) && (unchecked((int)(reg_16)) <= 31)))
                    {
                        return;
                    }
                    else if (((((unchecked((int)(reg_16)) >= 8) && (unchecked((int)(reg_16)) <= 13)) || ((unchecked((int)(reg_16)) >= 52) && (unchecked((int)(reg_16)) <= 53))) || ((unchecked((int)(reg_16)) >= 90) && (unchecked((int)(reg_16)) <= 103))))
                    {
                        WriteSubWord(address, ((data << 8) | (data & unchecked((uint)(255)))));
                        return;
                    }

                    if (((address & unchecked((uint)(1))) != 0))
                    {
                        _registers[((unchecked((int)(reg_16)) >> 1))].Low = unchecked((byte)(data));
                        return;
                    }

                    _registers[((unchecked((int)(reg_16)) >> 1))].High = unchecked((byte)(data));
                    return;
                }
            }
        }
    }
}
