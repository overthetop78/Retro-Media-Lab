using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Sega.MCE;

namespace RetroMediaLab.Chips.Tests.Shared.Controllers;

public sealed class MegaCdChipBus : ILc8951Bus, IMceGraphicsBus
{
    private Register16 _address;
    public Register16[] Registers { get; } = new Register16[256];
    public byte HardwareType => 2;
    public byte PendingInterrupts { get; set; }
    public int SubCycles { get; set; }
    public uint SubStopped { get; set; }
    public Memory<byte>[] WordRam { get; } = [new byte[0x20000], new byte[0x20000]];
    public byte[] WordRam2M { get; } = new byte[0x40000];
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
}
