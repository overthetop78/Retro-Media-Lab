using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public interface IMceGraphicsBus
{
    Register16[] Registers { get; }

    Memory<byte>[] WordRam { get; }

    byte[] WordRam2M { get; }

    ref Register16 CdcDataAddress { get; }

    Memory<byte> CdcRam { get; }

    int SubCycles { get; set; }

    uint SubStopped { get; set; }

    byte PendingInterrupts { get; set; }

    void UpdateSubIrq(uint mask);
}
