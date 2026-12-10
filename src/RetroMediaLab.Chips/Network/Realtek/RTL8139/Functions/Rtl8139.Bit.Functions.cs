namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static uint SetMasked(uint input, uint mask, uint current) =>
        (input & ~mask) | (current & mask);

    private static uint Mod2(uint value, uint size) => value & (size - 1);
    private static uint AlignReceive(uint value) => (value + 3) & ~3u;

    private static uint HardwareRevision(uint b30, uint b29, uint b28, uint b27, uint b26, uint b23, uint b22) =>
        b30 << 30 | b29 << 29 | b28 << 28 | b27 << 27 | b26 << 26 | b23 << 23 | b22 << 22;
}
