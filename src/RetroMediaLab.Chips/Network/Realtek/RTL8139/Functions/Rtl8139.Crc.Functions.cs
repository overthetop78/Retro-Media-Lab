namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    internal static uint NetCrc32(ReadOnlySpan<byte> packet)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in packet)
        {
            byte current = value;
            for (int bit = 0; bit < 8; bit++)
            {
                uint carry = (crc >> 31) ^ (uint)(current & 1);
                crc <<= 1;
                current >>= 1;
                if (carry != 0)
                    crc = (crc ^ 0x04c11db6) | carry;
            }
        }
        return crc;
    }

}
