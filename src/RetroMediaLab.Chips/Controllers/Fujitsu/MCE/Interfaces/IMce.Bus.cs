using RetroMediaLab.Chips.Common.Registers;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public interface IMceBus
{
    ref Register16 CdcDataAddress { get; }

    Memory<byte> CdcRam { get; }

    int SubCycles { get; set; }

    uint SubStopped { get; set; }

    void UpdateSubIrq(uint mask);
    void ApplyMemoryMapping(MceMemoryMapping mapping);
    void DetectSubPolling(uint mask);
    void SynchronizeSubPolling(uint mask);
    void SynchronizeMainCpu();
    byte ReadCdcRegister(byte address);
    void WriteCdcRegister(byte address, byte value);
    ushort PeekCdcTransferWord();
    void AdvanceCdcTransferWord();
    byte CdcAddressMask { get; }

    bool HasCdcDma { get; }

    void UpdateCdcDma(uint cycle);
    void InitializeCdcDma();
    void SuspendWordRamDma();
    void ResetSystem();
    void WriteDriveFader(uint value);

    void ProcessDriveCommand();
    uint MainCycleInSubClock { get; }

    ushort BootLatch { get; set; }

    void SelectProgramBank(uint control);
    void SynchronizeSubCpu();
    void DetectMainPolling(uint mask);
    void SynchronizeMainPolling(uint mask);
    void ResetSubCpu();
    void HaltSubCpu();
    void ReleaseSubHalt();
    void ReleaseSubWait();
    void SuspendProgramRamDma();
    void ResumeProgramRamDma();
    void ResumeWordRamDma();
    uint ReadMainBusByte(uint address);
    uint ReadMainBusWord(uint address);
    void WriteMainUnusedByte(uint address, uint data);
    void WriteMainUnusedWord(uint address, uint data);
    byte ReadPcm(uint address, uint cycle);
    void WritePcm(uint address, byte value, uint cycle);
    uint ReadSubOpenBusByte(uint address);
    void WriteSubUnusedByte(uint address, uint data);
}
