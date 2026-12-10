using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    public void WritePciConfiguration(uint address, uint value, uint size)
    {
        if (size is not (1 or 2 or 4) || address > 256u - size)
            throw new ArgumentOutOfRangeException(nameof(address));
        var pci = _state.Pci;
        for (int i = 0; i < size; i++)
        {
            int index = (int)address + i;
            byte data = (byte)(value >> (i * 8));
            byte mask = pci.WriteMask[index];
            if (index == 5 && (_state.Config3 & 1) != 0)
                mask |= 2;
            byte updated = (byte)((pci.Config[index] & ~mask) | (data & mask));
            if (index == 7)
                updated &= (byte)~(data & 0xf9); // PCI status W1C bits, RTL8139C §8.2.
            pci.Config[index] = updated;
        }
        for (int region = 0; region < 2; region++)
        {
            int bar = GetPciBar(pci, region);
            if (address < bar + 4 && address + size > bar)
            {
                uint stored = BinaryPrimitives.ReadUInt32LittleEndian(pci.Config.AsSpan(bar, 4));
                pci.Regions[region].Address = stored & (region == 0 ? 0xfffffffcu : 0xfffffff0u);
            }
        }
    }
}
