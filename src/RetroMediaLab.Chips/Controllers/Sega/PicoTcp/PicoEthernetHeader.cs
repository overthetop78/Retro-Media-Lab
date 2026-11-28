using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct PicoEthernetHeader
{
    internal const int Size = 14;

    internal fixed byte Destination[PicoConstants.EthernetSize];
    internal fixed byte Source[PicoConstants.EthernetSize];
    internal ushort Protocol;
}
