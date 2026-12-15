using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteSubWord(uint address, uint data)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
            {
                _bus.WritePcm((address >> 1) & PcmAddressMask, unchecked((byte)data), unchecked((uint)SubCycles));
                return;
            }

            switch ((address & unchecked((uint)(510))))
            {
                case 0:
                {
                    _registers[((6 >> 1))].High = unchecked((byte)((data >> 8)));
                    if ((!((data & unchecked((uint)(1))) != 0)))
                    {
                        _bus.ResetSystem();
                    }

                    return;
                }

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

                            _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & (~31)))) | (data & unchecked((uint)(29))))));
                            return;
                        }
                        else
                        {
                            if (((unchecked((int)(_registers[((3 >> 1))].Low)) & 4) != 0))
                            {
                                SwitchWordRam(unchecked((byte)(0)));
                                data |= unchecked((uint)(((~unchecked((int)(PendingDmna))) & 1)));
                                if ((!((data & unchecked((uint)(1))) != 0)))
                                {
                                    _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamOpenBus);
                                    _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam2MDirect);
                                    data |= unchecked((uint)(2));
                                    _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & (~31)))) | (data & unchecked((uint)(31))))));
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
                                _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & (~31)))) | (data & unchecked((uint)(29))))));
                                return;
                            }
                        }
                    }

                    _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & (~28)))) | (data & unchecked((uint)(28))))));
                    return;
                }

                case 4:
                {
                    _registers[((4 >> 1))].Word = unchecked((ushort)((data & unchecked((uint)((1792 | unchecked((int)(_bus.CdcAddressMask))))))));
                    if ((_bus.HasCdcDma))
                    {
                        _bus.UpdateCdcDma(unchecked((uint)(SubCycles)));
                    }

                    _bus.InitializeCdcDma();
                    _registers[((10 >> 1))].Word = unchecked((ushort)(0));
                    return;
                }

                case 6:
                {
                    _bus.WriteCdcRegister(unchecked((byte)(data)));
                    return;
                }

                case 8:
                {
                    _bus.ReadCdcHost(unchecked((byte)(67)));
                    return;
                }

                case 12:
                {
                    int ticks = ((SubCycles - Stopwatch) / (384 * 4));
                    Stopwatch += (ticks * (384 * 4));
                    _registers[((12 >> 1))].Word = unchecked((ushort)(0));
                    return;
                }

                case 14:
                {
                    _bus.SynchronizeSubPolling(unchecked((uint)((1 << 15))));
                    _registers[((15 >> 1))].Low = unchecked((byte)((data & unchecked((uint)(255)))));
                    return;
                }

                case 48:
                {
                    data &= unchecked((uint)(255));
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

                case 50:
                {
                    data &= unchecked((uint)(255));
                    _registers[((50 >> 1))].Low = unchecked((byte)(data));
                    _registers[(0)].High = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[(0)].High)) & 127))) | ((data & unchecked((uint)(4))) << 5))));
                    PendingInterrupts &= unchecked((byte)((unchecked((uint)(253)) | (data & unchecked((uint)(2))))));
                    UpdateSubIrq(((unchecked((uint)(PendingInterrupts)) & data) >> 1));
                    return;
                }

                case 52:
                {
                    if ((unchecked((int)(_bus.HardwareType)) == 1))
                    {
                        data = ((data >> 8) & unchecked((uint)(127)));
                        new ArrayPointer<ushort>(_bus.DriveFader)[(1)] = unchecked((ushort)(((unchecked((uint)(1024)) * data) / unchecked((uint)(127)))));
                    }
                    else if ((unchecked((int)(_bus.HardwareType)) == 2))
                    {
                        data = (data >> 8);
                        if (((data & unchecked((uint)(1))) != 0))
                            return;
                        data = ((((((data * unchecked((uint)(2050))) & unchecked((uint)(139536))) | ((data * unchecked((uint)(32800))) & unchecked((uint)(558144)))) * unchecked((uint)(65793))) >> 16) & unchecked((uint)(127)));
                        new ArrayPointer<ushort>(_bus.DriveFader)[(1)] = unchecked((ushort)(((unchecked((uint)(1024)) * (unchecked((uint)(127)) - data)) / unchecked((uint)(127)))));
                    }
                    else
                    {
                        new ArrayPointer<ushort>(_bus.DriveFader)[(1)] = unchecked((ushort)((data >> 4)));
                    }

                    return;
                }

                case 54:
                {
                    _registers[((55 >> 1))].Low = unchecked((byte)((data & unchecked((uint)(4)))));
                    return;
                }

                case 74:
                {
                    _registers[((74 >> 1))].Word = unchecked((ushort)(0));
                    _bus.ProcessDriveCommand();
                    break;
                }

                case 102:
                {
                    _registers[((102 >> 1))].Word = unchecked((ushort)(data));
                    StartGraphics(data, SubCycles);
                    return;
                }

                default:
                {
                    if (((address & unchecked((uint)(496))) == unchecked((uint)(32))))
                    {
                        _bus.SynchronizeSubPolling(unchecked((uint)((3 << unchecked((int)(((address - unchecked((uint)(16))) & unchecked((uint)(30)))))))));
                    }
                    else if (((address & unchecked((uint)(496))) == unchecked((uint)(16))))
                    {
                        return;
                    }

                    _registers[(int)(((address >> 1) & unchecked((uint)(255))))].Word = unchecked((ushort)(data));
                    return;
                }
            }
        }
    }
}
