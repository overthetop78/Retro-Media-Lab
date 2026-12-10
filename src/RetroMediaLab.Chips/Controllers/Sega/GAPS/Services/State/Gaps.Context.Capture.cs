using System.IO;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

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
