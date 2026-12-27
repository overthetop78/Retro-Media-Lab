namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private void WriteMainCpuControl(uint data)
    {
        unchecked
        {
            uint stopped = SubStopped;
            if ((data & SubCpuResetReleasedBit) != 0)
            {
                if ((_registers[ResetRegister].Low & SubCpuResetReleasedBit) == 0)
                    _bus.ResetSubCpu();
                if ((data & SubCpuBusRequestBit) != 0)
                    _bus.HaltSubCpu();
                else
                    _bus.ReleaseSubHalt();
                _registers[ResetRegister].Low = (byte)(data & SubCpuControlWriteMask);
            }
            else
            {
                _bus.HaltSubCpu();
                _registers[ResetRegister].Low = (byte)SubCpuBusRequestBit;
            }

            if ((SubStopped & SubCpuStopInstructionMask) != 0)
                _registers[ResetRegister].Low &= (byte)~SubCpuBusRequestBit;
            if (SubStopped != stopped)
            {
                if ((_registers[ResetRegister].Low & SubCpuBusRequestBit) != 0)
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
        }
    }

    private void WriteMainMemoryControl(uint data, uint writeMask)
    {
        unchecked
        {
            _bus.SynchronizeMainPolling(1u << (int)MemoryControlLowAddress);
            _bus.SelectProgramBank(data);
            if ((_registers[MemoryControlRegister].Low & WordRam1MMode) != 0)
            {
                if ((data & WordRamDmnaBit) != 0)
                    PendingDmna = 1;
                else
                {
                    data |= WordRamDmnaBit;
                    uint mask = writeMask | WordRamDmnaBit;
                    _registers[MemoryControlRegister].Word = (ushort)((_registers[MemoryControlRegister].Word & ~mask) | (data & mask));
                    return;
                }
            }
            else if ((data & WordRamDmnaBit) != 0)
            {
                PendingDmna = 1;
                _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamOpenBus);
                _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam2MDirect);
                _registers[MemoryControlRegister].Word = (ushort)((_registers[MemoryControlRegister].Word & ~(writeMask | WordRamDmnaBit | WordRamReturnBit)) | (data & (writeMask | WordRamDmnaBit)));
                if ((SubStopped & SubCpuWordRamWaitMask) != 0)
                {
                    SubCycles = (int)_bus.MainCycleInSubClock;
                    _bus.ReleaseSubWait();
                }
                if ((_registers[GraphicsControlRegister].High & GraphicsBusyValue) != 0)
                {
                    uint cycles = _bus.MainCycleInSubClock;
                    if (Cycles < cycles)
                        Cycles = cycles;
                }
                _bus.ResumeWordRamDma();
                return;
            }
            _registers[MemoryControlRegister].Word = (ushort)((_registers[MemoryControlRegister].Word & ~writeMask) | (data & writeMask));
        }
    }
}
