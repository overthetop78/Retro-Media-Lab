namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    internal static void WritePort(Rtl8139State state, ulong address, ulong value, uint size)
    {
        switch (size)
        {
            case 1: WriteByte(state, (byte)address, (uint)value); break;
            case 2: WriteWord(state, (byte)address, (uint)value); break;
            case 4: WriteDword(state, (byte)address, (uint)value); break;
        }
    }
}
