
namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static readonly uint[] NetCrc32Table = CreateNetCrc32Table();

    private static uint[] CreateNetCrc32Table()
    {
        var table = new uint[NetCrcTableLength];
        Crc32Msb.FillTable(table, NetCrcPolynomial);
        return table;
    }

    internal static uint NetCrc32(ReadOnlySpan<byte> packet)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in packet)
        {
            uint reversed = ((uint)value * 0x0802u & 0x22110u) |
                ((uint)value * 0x8020u & 0x88440u);
            reversed = ((reversed * 0x10101u) >> 16) & 0xffu;
            crc = (crc << 8) ^ NetCrc32Table[(crc >> 24) ^ reversed];
        }
        return crc;
    }
    private static partial class Crc32Msb
    {
        public static void FillTable(uint[] table, uint polynomial)
        {
            ArgumentNullException.ThrowIfNull(table);
            if (table.Length != 1 << BitsPerByte) throw new ArgumentException(null, nameof(table));
            table[0] = 0;
            for (int value = 1; value < table.Length; value++)
            {
                uint residue = table[value >> 1];
                // F(2n) = step(F(n)); F(2n + 1) = F(2n) XOR polynomial.
                table[value] = (residue << 1)
                    ^ ((residue & HighBit) != 0 ? polynomial : 0u)
                    ^ ((value & 1) != 0 ? polynomial : 0u);
            }
        }

    }

}
