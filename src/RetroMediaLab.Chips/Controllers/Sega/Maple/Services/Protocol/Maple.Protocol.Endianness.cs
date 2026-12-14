using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public static partial class MapleProtocol
{

    public static uint Swap32(uint value) => BinaryPrimitives.ReverseEndianness(value);

}
