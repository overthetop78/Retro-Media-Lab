namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class DreamcastTwinStickConstants
{
    internal const uint LeftUp = 0x0010, LeftDown = 0x0020, LeftLeft = 0x0040, LeftRight = 0x0080;
    internal const uint RightUp = 0x1000, RightDown = 0x2000, RightLeft = 0x4000, RightRight = 0x8000;
    internal const int DirectionThreshold = short.MaxValue / 2;
    internal const uint SourceD = 1u << 2, ButtonD = 1u << 11;
}
