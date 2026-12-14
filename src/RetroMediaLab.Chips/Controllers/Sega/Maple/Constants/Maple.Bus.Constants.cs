using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public static class MapleBusConstants
{
    public const int PortCount = 4;
    public const int DmaOutputWordCount = 1024 / sizeof(uint);

}
