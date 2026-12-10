using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

[StructLayout(LayoutKind.Sequential, Size = 24)]
internal struct Rtl8139PciRegion
{
    internal ulong Address;
    internal ulong Size;
    internal byte Type;
}
