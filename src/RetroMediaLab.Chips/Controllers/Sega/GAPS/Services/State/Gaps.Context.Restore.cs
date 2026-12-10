using System.IO;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void Deserialize(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(Registers);
        reader.BaseStream.ReadExactly(Ram);
        _dmaOffset = reader.ReadUInt32();
        _interruptPending = reader.ReadBoolean();
    }

}
