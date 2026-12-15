namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteMainByte(uint address, uint data)
    {
        unchecked
        {
            switch ((address & unchecked((uint)(63))))
            {
                case 0:
                {
                    if (((data & unchecked((uint)(1))) != 0))
                    {
                        if (((unchecked((int)(_registers[((50 >> 1))].Low)) & 4) != 0))
                        {
                            _bus.SynchronizeMainPolling(4294967288u);
                            _registers[(0)].High |= unchecked((byte)(1));
                            PendingInterrupts |= unchecked((byte)((1 << 2)));
                            _bus.UpdateSubIrq(unchecked((uint)(((unchecked((int)(PendingInterrupts)) & unchecked((int)(_registers[((50 >> 1))].Low))) >> 1))));
                        }
                    }

                    return;
                }

                case 1:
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

                    return;
                }

                case 2:
                {
                    _registers[((2 >> 1))].High = unchecked((byte)(data));
                    return;
                }

                case 3:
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
                            _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & (~194)))) | (data & unchecked((uint)(194))))));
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
                            _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & (~195)))) | (data & unchecked((uint)(194))))));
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

                    _registers[((3 >> 1))].Low = unchecked((byte)((unchecked((uint)((unchecked((int)(_registers[((2 >> 1))].Low)) & (~192)))) | (data & unchecked((uint)(192))))));
                    return;
                }

                case 14:
                case 15:
                {
                    _bus.SynchronizeMainPolling(unchecked((uint)((1 << 14))));
                    _registers[((14 >> 1))].High = unchecked((byte)(data));
                    return;
                }

                default:
                {
                    if (((address & unchecked((uint)(48))) == unchecked((uint)(16))))
                    {
                        _bus.SynchronizeMainPolling(unchecked((uint)((1 << unchecked((int)((address & unchecked((uint)(31)))))))));
                        if (((address & unchecked((uint)(1))) != 0))
                        {
                            _registers[(int)(((address >> 1) & unchecked((uint)(255))))].Low = unchecked((byte)(data));
                            return;
                        }

                        _registers[(int)(((address >> 1) & unchecked((uint)(255))))].High = unchecked((byte)(data));
                        return;
                    }

                    _bus.WriteMainUnusedByte(address, data);
                    return;
                }
            }
        }
    }
}
