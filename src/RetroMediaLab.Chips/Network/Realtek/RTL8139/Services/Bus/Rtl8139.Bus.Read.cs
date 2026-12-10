namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    internal static ulong ReadPort(Rtl8139State state, ulong address, uint size) => size switch
    {
        1 => ReadByte(state, (byte)address),
        2 => ReadWord(state, (byte)address),
        4 => ReadDword(state, (byte)address),
        _ => ulong.MaxValue
    };
}
