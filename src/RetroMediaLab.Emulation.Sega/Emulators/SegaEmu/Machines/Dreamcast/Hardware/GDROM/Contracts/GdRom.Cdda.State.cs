using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    [StructLayout(LayoutKind.Explicit, Size = 4)]
    internal struct CddaAddress
    {
        [FieldOffset(0)]
        internal uint Fad;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Cdda
    {
        internal CddaStatus Status;
        internal uint Repeats;
        internal CddaAddress CurrentAddress;
        internal CddaAddress EndAddress;
        internal CddaAddress StartAddress;
    }
}
