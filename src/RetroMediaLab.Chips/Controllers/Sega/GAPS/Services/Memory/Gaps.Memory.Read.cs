using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadMemory(uint address, uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;

        int offset = (int)(address & GapsRamMask);

        if (size == 1)
            return Ram[offset];

        if (offset <= GapsRamSize - (int)size)
        {
            ReadOnlySpan<byte> memory =
                Ram.AsSpan(offset);

            return size switch
            {
                2 => BinaryPrimitives
                    .ReadUInt16LittleEndian(memory),

                4 => BinaryPrimitives
                    .ReadUInt32LittleEndian(memory),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(size))
            };
        }

        Span<byte> bytes = stackalloc byte[4];
        bytes.Clear();

        ReadDma(address, bytes[..(int)size]);

        return BinaryPrimitives
            .ReadUInt32LittleEndian(bytes);
    }
}
