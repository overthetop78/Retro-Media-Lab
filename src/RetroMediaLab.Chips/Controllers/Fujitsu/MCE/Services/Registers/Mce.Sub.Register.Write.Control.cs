namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private void WriteSubMemoryControl(uint data)
    {
        unchecked
        {
            _bus.SynchronizeSubPolling(1u << (int)MemoryControlLowAddress);
            if (((data ^ _registers[MemoryControlRegister].Low) & SubMemoryControlTransitionMask) != 0)
            {
                if ((data & WordRam1MMode) != 0)
                {
                    if ((_registers[MemoryControlRegister].Low & WordRam1MMode) == 0)
                        SwitchWordRam(WordRam1MMode);
                    if ((data & WordRamReturnBit) != 0)
                    {
                        _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamBank1);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.MainCellRamBank1);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.SubDotRamBank0);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamBank0);
                        PendingDmna = 0;
                    }
                    else
                    {
                        _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamBank0);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.MainCellRamBank0);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.SubDotRamBank1);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamBank1);
                    }
                    _registers[MemoryControlRegister].Low = (byte)((_registers[MemoryControlRegister].Low & ~SubMemoryControlWriteMask) | (data & SubMemoryControlNoDmnaMask));
                    return;
                }

                if ((_registers[MemoryControlRegister].Low & WordRam1MMode) != 0)
                {
                    SwitchWordRam(0);
                    data |= ~(uint)PendingDmna & WordRamReturnBit;
                    if ((data & WordRamReturnBit) == 0)
                    {
                        _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRamOpenBus);
                        _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam2MDirect);
                        data |= WordRamDmnaBit;
                        _registers[MemoryControlRegister].Low = (byte)((_registers[MemoryControlRegister].Low & ~SubMemoryControlWriteMask) | (data & SubMemoryControlWriteMask));
                        return;
                    }
                }
                if ((data & WordRamReturnBit) != 0)
                {
                    if ((_registers[GraphicsControlRegister].High & GraphicsBusyValue) != 0)
                        Update(SubCycles);
                    _bus.SuspendWordRamDma();
                    PendingDmna = 0;
                    _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRam2MDirect);
                    _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamWait);
                    _registers[MemoryControlRegister].Low = (byte)((_registers[MemoryControlRegister].Low & ~SubMemoryControlWriteMask) | (data & SubMemoryControlNoDmnaMask));
                    return;
                }
            }
            _registers[MemoryControlRegister].Low = (byte)((_registers[MemoryControlRegister].Low & ~SubMemoryPriorityModeMask) | (data & SubMemoryPriorityModeMask));
        }
    }

    private void RestartSubCdcDma()
    {
        if (_bus.HasCdcDma)
            _bus.UpdateCdcDma(unchecked((uint)SubCycles));
        _bus.InitializeCdcDma();
        _registers[TransferAddressRegister].Word = 0;
    }

    private void WriteSubTimer(uint data)
    {
        unchecked
        {
            if (data != 0)
            {
                Timer = (int)((data + 1u) * (uint)TimerCyclesPerTick);
                Timer += (int)((uint)SubCycles - ElapsedCycles);
            }
            else
                Timer = 0;
            _registers[TimerRegister].Low = (byte)data;
        }
    }

    private void WriteSubInterruptMask(uint data)
    {
        unchecked
        {
            _registers[InterruptMaskRegister].Low = (byte)data;
            _registers[ResetRegister].High = (byte)((uint)(_registers[ResetRegister].High & MainInterruptEnableStatusClearMask) | ((data & MainCpuInterruptPendingMask) << MainInterruptEnableMirrorShift));
            PendingInterrupts &= (byte)(GraphicsInterruptClearMask | (data & GraphicsInterruptMask));
            UpdateSubIrq(((uint)PendingInterrupts & data) >> InterruptPriorityShift);
        }
    }
}
