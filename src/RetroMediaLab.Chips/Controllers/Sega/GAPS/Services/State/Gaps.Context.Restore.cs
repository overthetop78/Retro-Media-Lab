using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void Deserialize(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(Registers);

        reader.BaseStream.ReadExactly(Ram);

        _dmaOffset =
            reader.ReadUInt32() & GapsRamMask;

        _interruptPending =
            reader.ReadBoolean();

        SetInterrupt();
    }
}
