using System.Diagnostics;
using System.IO;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void Serialize(BinaryWriter writer)
    {
        foreach (uint value in Registers.Registers)
            writer.Write(value);
        writer.Write(SB_ISTNRM1);
    }

}
