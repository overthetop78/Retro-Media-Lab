namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public unsafe partial struct MapleMessage
{
    public const int HeaderSize = 4;
    public const int PayloadCapacity = byte.MaxValue * sizeof(uint);
    public const int FrameCapacity = HeaderSize + PayloadCapacity;

}
