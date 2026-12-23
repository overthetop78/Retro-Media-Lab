using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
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
