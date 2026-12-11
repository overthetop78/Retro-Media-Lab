using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    [StructLayout(LayoutKind.Explicit, Size = 4)]
    internal struct CddaAddress
    {
        [FieldOffset(0)]
        internal uint Fad;
        [FieldOffset(0)]
        internal byte B0;
        [FieldOffset(1)]
        internal byte B1;
        [FieldOffset(2)]
        internal byte B2;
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
