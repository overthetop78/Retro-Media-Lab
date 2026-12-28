using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
internal sealed partial class Scd
{
    void IMceBus.DetectSubPolling(uint mask) => s68k_poll_detect(mask);
    void IMceBus.SynchronizeSubPolling(uint mask) => SynchronizeMain(mask);
    void IMceBus.SynchronizeMainCpu() => SynchronizeMain(0);
    byte IMceBus.ReadCdcRegister(byte address) => _cdc.ReadRegister(address);
    void IMceBus.WriteCdcRegister(byte address, byte value) => _cdc.WriteRegister(address, value);
    ushort IMceBus.PeekCdcTransferWord() => _cdc.PeekTransferWord();
    void IMceBus.AdvanceCdcTransferWord() => _cdc.AdvanceTransferWord();
    byte IMceBus.CdcAddressMask => _cdcAddressMask;

    bool IMceBus.HasCdcDma => cdc_dma is not null;

    void IMceBus.UpdateCdcDma(uint cycle) => cdc_dma_update(cycle);
    void IMceBus.InitializeCdcDma() => cdc_dma_init();
    void IMceBus.SuspendWordRamDma()
    {
        if (cdc_dma != word_ram_2M_dma_callback)
            return;
        cdc_dma_update(unchecked((uint)SubCycles));
        cdc_halted_dma = cdc_dma;
        cdc_dma = null;
    }

    void IMceBus.ResetSystem() => scd_reset(0);
    void IMceBus.WriteDriveFader(uint value) => WriteDriveFader(value);

    void IMceBus.ProcessDriveCommand() => cdd_process();
    private uint MainCycleInSubClock => unchecked((uint)MainCycles * cycles_per_line / MainCyclesPerLine);

    uint IMceBus.MainCycleInSubClock => MainCycleInSubClock;

    ushort IMceBus.BootLatch { get => (memory_map[cd_boot].@base + BootLatchOffset).Cast<ushort>()[0]; set => (memory_map[cd_boot].@base + BootLatchOffset).Cast<ushort>()[0] = value; }

    public void SelectProgramBank(uint control)
    {
        memory_map[cd_boot + 2].@base = new ArrayPointer<byte>(prg_ram) + (int)((control & ProgramBankMask) << ProgramBankShift);
        memory_map[cd_boot + 3].@base = memory_map[cd_boot + 2].@base + MemoryPageSize;
    }

    void IMceBus.SynchronizeSubCpu() { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(() => _host.SynchronizeSubCpu()); else _host.SynchronizeSubCpu(); }
    void IMceBus.DetectMainPolling(uint mask) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(mask, static (board, requested) => board._host.DetectMainPolling(requested)); else _host.DetectMainPolling(mask); }
    void IMceBus.SynchronizeMainPolling(uint mask) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(mask, static (board, requested) => board._host.SynchronizeMainPolling(requested)); else _host.SynchronizeMainPolling(mask); }
    void IMceBus.ResetSubCpu() => ResetSubCpu();
    void IMceBus.HaltSubCpu() => HaltSubCpu();
    void IMceBus.ReleaseSubHalt() => ReleaseSubHalt();
    void IMceBus.ReleaseSubWait() => ReleaseSubWait();
    void IMceBus.SuspendProgramRamDma()
    {
        if (cdc_dma != ProgramDmaCallback)
            return;
        cdc_dma_update(MainCycleInSubClock);
        cdc_halted_dma = cdc_dma;
        cdc_dma = null;
    }

    void IMceBus.ResumeProgramRamDma() => ResumeMceDma(ProgramDmaCallback);
    void IMceBus.ResumeWordRamDma() => ResumeMceDma(WordRam2MDmaCallback);
    private void ResumeMceDma(Action<uint> transfer)
    {
        if (cdc_halted_dma != transfer)
            return;
        uint cycles = MainCycleInSubClock;
        cdc_dma = transfer;
        cdc_halted_dma = null;
        if (unchecked((uint)cdc_cycles[0]) < cycles)
            cdc_cycles[0] = unchecked((int)cycles);
    }

    uint IMceBus.ReadMainBusByte(uint address) => m68k_read_bus_8(address);
    uint IMceBus.ReadMainBusWord(uint address) => m68k_read_bus_16(address);
    void IMceBus.WriteMainUnusedByte(uint address, uint data) => m68k_unused_8_w(address, data);
    void IMceBus.WriteMainUnusedWord(uint address, uint data) => m68k_unused_16_w(address, data);
    byte IMceBus.ReadPcm(uint address, uint cycle) => _pcm.Read(address, cycle);
    void IMceBus.WritePcm(uint address, byte value, uint cycle) => _pcm.Write(address, value, cycle);
    uint IMceBus.ReadSubOpenBusByte(uint address) => s68k_read_bus_8(address);
    void IMceBus.WriteSubUnusedByte(uint address, uint data) => s68k_unused_8_w(address, data);
}
