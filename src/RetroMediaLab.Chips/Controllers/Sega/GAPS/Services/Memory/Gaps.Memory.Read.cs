using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadMemory(uint address, uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        bytes.Clear();
        ReadDma(address, bytes[..(int)size]);
        return BinaryPrimitives.ReadUInt32LittleEndian(bytes);
    }
}
