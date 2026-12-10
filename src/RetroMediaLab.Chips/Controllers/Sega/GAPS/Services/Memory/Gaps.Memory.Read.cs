using System.Buffers.Binary;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadMemory(uint address, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        bytes.Clear();
        if ((address & 0x8000) != 0)
            address += _dmaOffset;
        address &= GapsRamMask;
        if (address + size > GapsRamSize)
        {
            int first = GapsRamSize - (int)address;
            Ram.AsSpan((int)address, first).CopyTo(bytes);
            Ram.AsSpan(0, (int)size - first).CopyTo(bytes[first..]);
        }
        else
            Ram.AsSpan((int)address, (int)size).CopyTo(bytes);
        return BinaryPrimitives.ReadUInt32LittleEndian(bytes);

    }
}
