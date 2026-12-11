using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    [StructLayout(LayoutKind.Explicit, Size = SpiPacketByteCount)]
    private struct SpiCommandInfo
    {
        [FieldOffset(0)]
        internal byte CommandCode;
        [FieldOffset(0)]
        internal fixed byte CommandData[12];
        [FieldOffset(0)]
        internal fixed ushort CommandWords[SpiPacketWordCount];
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    private struct PacketCommand
    {
        [FieldOffset(0)]
        internal uint Index;
        [FieldOffset(4)]
        internal fixed ushort Words[SpiPacketWordCount];
        [FieldOffset(4)]
        internal fixed byte Bytes[SpiPacketByteCount];
        [FieldOffset(4)]
        internal ReadBlock ReadBlock;
    }
}
