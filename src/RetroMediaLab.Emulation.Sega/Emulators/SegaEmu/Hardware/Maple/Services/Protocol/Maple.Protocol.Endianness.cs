using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleProtocol
{

    public static uint Swap32(uint value) => BinaryPrimitives.ReverseEndianness(value);

}
