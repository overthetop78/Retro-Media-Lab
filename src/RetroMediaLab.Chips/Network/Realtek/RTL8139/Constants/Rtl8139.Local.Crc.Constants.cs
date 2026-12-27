namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static partial class Crc32Msb
    {
        private const int BitsPerByte = 8;
        private const uint HighBit = 0x80000000u;
    }
}
