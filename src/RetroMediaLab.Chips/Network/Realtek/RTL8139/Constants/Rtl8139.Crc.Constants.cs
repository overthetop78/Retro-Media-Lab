namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int NetCrcTableLength = byte.MaxValue + 1;
    private const uint NetCrcPolynomial = 0x04c11db7u;
}
