namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

internal sealed class Rtl8139Eeprom
{
    internal readonly ushort[] Contents = new ushort[64];
    internal bool WriteEnabled;
    internal int Mode;
    internal uint Tick;
    internal byte Address;
    internal ushort Input;
    internal ushort Output;
    internal byte Cs;
    internal byte Sk;
    internal byte Di;
    internal byte Do;
}
