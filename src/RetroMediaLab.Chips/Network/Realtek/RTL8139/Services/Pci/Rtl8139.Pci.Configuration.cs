using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    public void WritePciConfiguration(
        uint address,
        uint value,
        uint size)
    {
        if (size is not (1 or 2 or 4) ||
            address > 256u - size)
        {
            throw new ArgumentOutOfRangeException(
                nameof(address));
        }

        var pci = _state.Pci;
        uint end = address + size;

        for (int i = 0; i < size; i++)
        {
            int index = (int)address + i;

            byte data = (byte)(value >> (i * 8));
            byte mask = pci.WriteMask[index];

            if (index == 5 && (_state.Config3 & 1) != 0)
                mask |= 2;

            byte updated = (byte)(
                (pci.Config[index] & ~mask) |
                (data & mask));

            if (index == 7)
                updated &= (byte)~(data & 0xF9);

            pci.Config[index] = updated;
        }

        if (address < 0x14 && end > 0x10)
        {
            uint stored =
                BinaryPrimitives.ReadUInt32LittleEndian(
                    pci.Config.AsSpan(0x10, 4));

            pci.Regions[0].Address =
                stored & 0xFFFFFFFCu;
        }

        if (address < 0x18 && end > 0x14)
        {
            uint stored =
                BinaryPrimitives.ReadUInt32LittleEndian(
                    pci.Config.AsSpan(0x14, 4));

            pci.Regions[1].Address =
                stored & 0xFFFFFFF0u;
        }
    }
}
