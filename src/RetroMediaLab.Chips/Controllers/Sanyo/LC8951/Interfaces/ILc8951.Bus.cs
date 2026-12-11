using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public interface ILc8951Bus
{
    Register16[] Registers { get; }

    byte HardwareType { get; }

    byte PendingInterrupts { get; set; }

    int SubCycles { get; set; }

    uint SubStopped { get; set; }

    void UpdateSubIrq(uint mask);
    void DmaPcm(uint length);
    void DmaProgramRam(uint length);
    void DmaWordRam0(uint length);
    void DmaWordRam1(uint length);
    void DmaWordRam2M(uint length);
    void ReadCdData(Span<byte> destination, Span<byte> subheader);
}
