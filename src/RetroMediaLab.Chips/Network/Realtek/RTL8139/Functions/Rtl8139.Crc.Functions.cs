namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static readonly uint[] NetCrc32Table = CreateNetCrc32Table();

    private static uint[] CreateNetCrc32Table()
    {
        var table = new uint[256];
        for (int i = 0; i < table.Length; i++)
        {
            uint crc = (uint)i << 24;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc << 1) ^ ((crc & 0x80000000u) != 0 ? 0x04c11db7u : 0u);
            table[i] = crc;
        }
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
}
