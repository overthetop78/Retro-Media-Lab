using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

namespace RetroMediaLab.Chips.Tests.Shared.Controllers;

public sealed class MegaCdChipBus : ILc8951Bus, IMceBus
{
    private Mce? _controller;
    public Mce Controller => _controller ??= new(this, MceRevision.Mce2);
    private readonly Action<uint>?[] _routes;
    public MegaCdChipBus() => _routes = [null, DmaPcm, DmaProgramRam, DmaWordRam0, DmaWordRam1, DmaWordRam2M];
    public int CurrentCycle => SubCycles;
    public int ClockFrequency => 50_000_000;
    public void RequestInterrupt()
    {
        if ((Registers[0x32 >> 1].Low & 0x20) == 0) return;
        PendingInterrupts |= 0x20;
        UpdateSubIrq((uint)((PendingInterrupts & Registers[0x32 >> 1].Low) >> 1));
    }
    public void ResetHostInterface()
    {
        Registers[2].Low = 0;
        if ((PendingInterrupts & 0x20) == 0) return;
        PendingInterrupts &= 0xdf;
        UpdateSubIrq((uint)((PendingInterrupts & Registers[0x32 >> 1].Low) >> 1));
    }
    public void StartTransfer(bool restarted) { }
    public void CompleteTransfer(int cycle, bool dma)
    {
        Registers[2].High = dma ? (byte)((Registers[2].High & 7) | 0x80) : (byte)(Registers[2].High | 0x80);
        if (!dma || (SubStopped & 0x10) == 0) return;
        SubCycles = Math.Max(SubCycles, cycle);
        SubStopped = 0;
    }
    public byte CaptureTransfer(Action<uint>? active, Action<uint>? suspended)
    {
        if (active is not null)
            for (byte i = 1; i < _routes.Length; i++)
                if (active == _routes[i]) return i;
        return suspended == _routes[2] ? (byte)6 : suspended == _routes[5] ? (byte)7 : (byte)0;
    }
    public void RestoreTransfer(byte index, out Action<uint>? active, out Action<uint>? suspended)
    {
        active = index is >= 1 and <= 5 ? _routes[index] : null;
        suspended = index == 6 ? _routes[2] : index == 7 ? _routes[5] : null;
    }
    public void ReadSector(Span<byte> destination, Span<byte> subheader) => ReadCdData(destination, subheader);
    public bool ReadRawSector(Memory<byte> destination) { destination.Span.Fill(0x5a); return true; }
    private Register16 _address;
    public Register16[] Registers => Controller.Registers;
    public byte PendingInterrupts { get => Controller.PendingInterrupts; set => Controller.PendingInterrupts = value; }
    public int SubCycles { get; set; }
    public uint SubStopped { get; set; }
    public Memory<byte>[] WordRam => Controller.WordRam;
    public byte[] WordRam2M => Controller.WordRam2M;
    public byte[] CdcBytes { get; } = new byte[18736];
    public Memory<byte> CdcRam => CdcBytes;
    public ref Register16 CdcDataAddress => ref _address;
    public List<uint> Transfers { get; } = [];
    public List<uint> Interrupts { get; } = [];
    public void UpdateSubIrq(uint mask) => Interrupts.Add(mask);
    public void DmaPcm(uint length) => Transfers.Add(length);
    public void DmaProgramRam(uint length) => Transfers.Add(length);
    public void DmaWordRam0(uint length) => Transfers.Add(length);
    public void DmaWordRam1(uint length) => Transfers.Add(length);
    public void DmaWordRam2M(uint length) => Transfers.Add(length);
    public void ReadCdData(Span<byte> destination, Span<byte> subheader) => destination.Fill(0x5a);
    public void ApplyMemoryMapping(MceMemoryMapping mapping) { }
    public void DetectSubPolling(uint mask) { }
    public void SynchronizeSubPolling(uint mask) { }
    public void SynchronizeMainCpu() { }
    public byte ReadCdcRegister(byte address) => 0;
    public void WriteCdcRegister(byte address, byte value) { }
    public ushort PeekCdcTransferWord() => 0;
    public void AdvanceCdcTransferWord() { }
    public byte CdcAddressMask => 0x1f;
    public bool HasCdcDma => false;
    public void UpdateCdcDma(uint cycle) { }
    public void InitializeCdcDma() { }
    public void SuspendWordRamDma() { }
    public void ResetSystem() { }
    public void WriteDriveFader(uint value) { }
    public void ProcessDriveCommand() { }
    public uint MainCycleInSubClock => unchecked((uint)SubCycles);
    public ushort BootLatch { get; set; }
    public void SelectProgramBank(uint control) { }
    public void SynchronizeSubCpu() { }
    public void DetectMainPolling(uint mask) { }
    public void SynchronizeMainPolling(uint mask) { }
    public void ResetSubCpu() { }
    public void HaltSubCpu() { }
    public void ReleaseSubHalt() { }
    public void ReleaseSubWait() { }
    public void SuspendProgramRamDma() { }
    public void ResumeProgramRamDma() { }
    public void ResumeWordRamDma() { }
    public uint ReadMainBusByte(uint address) => 0xff;
    public uint ReadMainBusWord(uint address) => 0xffff;
    public void WriteMainUnusedByte(uint address, uint data) { }
    public void WriteMainUnusedWord(uint address, uint data) { }
    public byte ReadPcm(uint address, uint cycle) => 0;
    public void WritePcm(uint address, byte value, uint cycle) { }
    public uint ReadSubOpenBusByte(uint address) => 0xff;
    public void WriteSubUnusedByte(uint address, uint data) { }
}
