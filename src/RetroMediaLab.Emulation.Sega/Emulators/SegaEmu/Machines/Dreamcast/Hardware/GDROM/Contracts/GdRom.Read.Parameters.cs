using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    [StructLayout(LayoutKind.Sequential)]
    private struct ReadParameters
    {
        internal uint StartSector;
        internal uint RemainingSectors;
        internal uint SectorType;
    }

    [StructLayout(LayoutKind.Explicit, Size = 12)]
    private struct ReadBlock
    {
        [FieldOffset(0)]
        internal byte CommandCode;
        [FieldOffset(1)]
        private byte _parameters;
        [FieldOffset(2)]
        internal fixed byte Block[10];
        [FieldOffset(0)]
        internal fixed byte Bytes[12];
        internal readonly uint ParameterType => (uint)(_parameters & 1);
        internal readonly uint ExpectedDataType => (uint)(_parameters >> 1) & 7;
        internal readonly uint Other => (uint)(_parameters >> 4) & 1;
        internal readonly uint Data => (uint)(_parameters >> 5) & 1;
        internal readonly uint Subheader => (uint)(_parameters >> 6) & 1;
        internal readonly uint Header => (uint)(_parameters >> 7) & 1;
    }
}
