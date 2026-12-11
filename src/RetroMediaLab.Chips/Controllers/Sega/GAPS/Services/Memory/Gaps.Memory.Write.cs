using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private void WriteMemory(
        uint address,
        uint data,
        uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;

        int offset = (int)(address & GapsRamMask);

        if (size == 1)
        {
            Ram[offset] = unchecked((byte)data);
            return;
        }

        if (offset <= GapsRamSize - (int)size)
        {
            Span<byte> memory = Ram.AsSpan(offset);

            switch (size)
            {
                case 2:
                    BinaryPrimitives.WriteUInt16LittleEndian(
                        memory, unchecked((ushort)data));
                    return;

                case 4:
                    BinaryPrimitives.WriteUInt32LittleEndian(
                        memory, data);
                    return;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(size));
            }
        }

        Span<byte> bytes = stackalloc byte[4];

        BinaryPrimitives.WriteUInt32LittleEndian(
            bytes, data);

        WriteDma(address, bytes[..(int)size]);
    }
}
