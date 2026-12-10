using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private void WriteMemory(uint address, uint data, uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, data);
        WriteDma(address, bytes[..(int)size]);
    }
}
