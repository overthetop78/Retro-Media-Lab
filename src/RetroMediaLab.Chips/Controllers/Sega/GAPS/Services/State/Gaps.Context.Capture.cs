using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void Serialize(BinaryWriter writer)
    {
        writer.Write(Registers);
        writer.Write(Ram);
        writer.Write(_dmaOffset);
        writer.Write(_interruptPending);
    }

}
