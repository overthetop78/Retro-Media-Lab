using System.Buffers.Binary;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private void WriteMemory(uint address, uint data, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, data);
        if ((address & 0x8000) != 0)
            address += _dmaOffset;
        address &= GapsRamMask;
        if (address + size > GapsRamSize)
        {
            int first = GapsRamSize - (int)address;
            bytes[..first].CopyTo(Ram.AsSpan((int)address));
            bytes.Slice(first, (int)size - first).CopyTo(Ram);
        }
        else
            bytes[..(int)size].CopyTo(Ram.AsSpan((int)address));
        return;

    }
}
