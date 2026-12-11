using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{
    public void Deserialize(BinaryReader reader, int version)
    {
        Span<uint> registers = Registers.Registers;
        for (int i = 0; i < registers.Length; i++)
            registers[i] = reader.ReadUInt32();
        if (version < HollyBusConstants.RegisterBankContextVersion)
            SB_ISTNRM = reader.ReadUInt32();
        if (version >= HollyBusConstants.SecondaryInterruptContextVersion)
            SB_ISTNRM1 = reader.ReadUInt32();
        else
            SB_ISTNRM1 = 0;
        if (version < HollyBusConstants.RegisterBankContextVersion)
        {
            if (version < HollyBusConstants.LegacyDmaContextVersion)
            {
                _ = reader.ReadUInt32();
                _ = reader.ReadUInt32();
            }
            SB_ADST = reader.ReadUInt32();
        }
        Interrupts.InvalidatePending();
        Host.SynchronizeExternalInterrupts();
    }
}
