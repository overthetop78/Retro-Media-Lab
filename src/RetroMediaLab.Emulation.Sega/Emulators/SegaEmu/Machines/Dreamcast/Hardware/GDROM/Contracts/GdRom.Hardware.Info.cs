using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct DriveHardwareInfo
    {
        internal fixed byte Reserved0[2];
        internal byte Speed;
        internal byte Reserved1;
        internal byte StandbyHigh;
        internal byte StandbyLow;
        internal byte ReadFlags;
        internal fixed byte Reserved2[2];
        internal byte ReadRetry;
        internal fixed byte DriveInfo[8];
        internal fixed byte SystemVersion[8];
        internal fixed byte SystemDate[6];
    }
}
