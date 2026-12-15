namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteMainWord(uint address, uint data)
    {
        unchecked
        {
            switch ((address & unchecked((uint)(62))))
            {
                case 0:
                {
                    uint halted = SubStopped;
                    if (((data & unchecked((uint)(1))) != 0))
                    {
                        if ((!((unchecked((int)(_registers[(0)].Low)) & 1) != 0)))
                        {
                            _bus.ResetSubCpu();
                        }

                        if (((data & unchecked((uint)(2))) != 0))
                        {
                            _bus.HaltSubCpu();
                        }
                        else
                        {
                            _bus.ReleaseSubHalt();
                        }

                        _registers[(0)].Low = unchecked((byte)((data & unchecked((uint)(3)))));
                    }
                    else
                    {
                        _bus.HaltSubCpu();
                        _registers[(0)].Low = unchecked((byte)(2));
                    }

                    if (((SubStopped & unchecked((uint)(1))) != 0))
                    {
                        _registers[(0)].Low &= unchecked((byte)((~2)));
                    }

                    if ((SubStopped != halted))
                    {
                        if (((unchecked((int)(_registers[(0)].Low)) & 2) != 0))
                        {
                            _bus.ApplyMemoryMapping(MceMemoryMapping.MainProgramRamDirect);
                            _bus.SuspendProgramRamDma();
                        }
                        else
                        {
                            _bus.ApplyMemoryMapping(MceMemoryMapping.MainProgramRamOpenBus);
                            _bus.ResumeProgramRamDma();
                        }
                    }

                    if (((data & unchecked((uint)(256))) != 0))
                    {
                        if (((unchecked((int)(_registers[((50 >> 1))].Low)) & 4) != 0))
                        {
                            _registers[(0)].High |= unchecked((byte)(1));
                            PendingInterrupts |= unchecked((byte)((1 << 2)));
                            _bus.UpdateSubIrq(unchecked((uint)(((unchecked((int)(PendingInterrupts)) & unchecked((int)(_registers[((50 >> 1))].Low))) >> 1))));
                        }
                    }

                    return;
                }

                case 2:
                {
                    _bus.SynchronizeMainPolling(unchecked((uint)((1 << 3))));
                    _bus.SelectProgramBank(data);
                    if (((unchecked((int)(_registers[((3 >> 1))].Low)) & 4) != 0))
                    {
                        if (((data & unchecked((uint)(2))) != 0))
                        {
                            PendingDmna = unchecked((byte)(1));
                        }
                        else
                        {
                            data |= unchecked((uint)(2));
                            _registers[((2 >> 1))].Word = unchecked((ushort)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Word)) & (~65474)))) | (data & unchecked((uint)(65474))))));
                            return;
                        }
                    }
                    else
                    {
                        if (((data & unchecked((uint)(2))) != 0))
                        {
                            PendingDmna = unchecked((byte)(1));
                            _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamOpenBus);
                            _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam2MDirect);
                            _registers[((2 >> 1))].Word = unchecked((ushort)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Word)) & (~65475)))) | (data & unchecked((uint)(65474))))));
                            if (((SubStopped & unchecked((uint)(4))) != 0))
                            {
                                SubCycles = unchecked((int)(_bus.MainCycleInSubClock));
                                _bus.ReleaseSubWait();
                            }

                            if (((unchecked((int)(_registers[((88 >> 1))].High)) & 128) != 0))
                            {
                                uint cycles = _bus.MainCycleInSubClock;
                                if ((Cycles < cycles))
                                {
                                    Cycles = cycles;
                                }
                            }

                            _bus.ResumeWordRamDma();
                            return;
                        }
                    }

                    _registers[((2 >> 1))].Word = unchecked((ushort)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Word)) & (~65472)))) | (data & unchecked((uint)(65472))))));
                    return;
                }

                case 6:
                {
                    _bus.BootLatch = unchecked((ushort)(data));
                    return;
                }

                case 8:
                {
                    _bus.ReadCdcHost(unchecked((byte)(66)));
                    return;
                }

                case 14:
                {
                    _bus.SynchronizeMainPolling(unchecked((uint)((1 << 14))));
                    _registers[((14 >> 1))].High = unchecked((byte)((data & unchecked((uint)(255)))));
                    return;
                }

                default:
                {
                    if (((address & unchecked((uint)(48))) == unchecked((uint)(16))))
                    {
                        _bus.SynchronizeMainPolling(unchecked((uint)((3 << unchecked((int)((address & unchecked((uint)(30)))))))));
                        _registers[(int)(((address >> 1) & unchecked((uint)(255))))].Word = unchecked((ushort)(data));
                        return;
                    }

                    _bus.WriteMainUnusedWord(address, data);
                    return;
                }
            }
        }
    }
}
