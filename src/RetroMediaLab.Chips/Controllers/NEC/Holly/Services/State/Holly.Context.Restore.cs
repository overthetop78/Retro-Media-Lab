using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void Deserialize(BinaryReader reader)
    {
        Span<uint> registers = Registers.Registers;
        for (int i = 0; i < registers.Length; i++)
            registers[i] = reader.ReadUInt32();
        SB_ISTNRM1 = reader.ReadUInt32();
        Interrupts.InvalidatePending();
        Host.SynchronizeExternalInterrupts();
    }
}
