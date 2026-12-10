namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int MinimumPacketSize = 60;
    private const int VlanHeaderLength = 4;
    private static ReadOnlySpan<byte> BroadcastMac => [255, 255, 255, 255, 255, 255];
}
