using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Constants;

internal static class AcornSystem3M6809VideoConstants
{
    internal const int StateVersion = 1;
    internal const int Width = 480;
    internal const int Height = 250;
    internal const int PixelBytes = 4;
    internal const int FrameBytes = Width * Height * PixelBytes;
    internal const int TeletextRamBytes = 1024;
    internal const int TeletextRamStart = 0x0400;
    internal const int TeletextCrtcStart = 0x0800;
    internal const int TeletextCrtcMirror = 0xfe;
    internal const int TeletextCellPixels = 12;
    internal const int TeletextHalfDotsPerCharacter = 12;
    internal const int TeletextViewportHalfDots = TeletextSaa5050.OutputDelayHalfClocks;
    private static readonly uint[] TeletextColourPixels = [0, 0x00ff0000, 0x0000ff00, 0x00ffff00, 0x000000ff, 0x00ff00ff, 0x0000ffff, 0x00ffffff];
    internal static ReadOnlySpan<uint> TeletextColours => TeletextColourPixels;
    internal const int TeletextRasterMultiplier = 2;
    internal const int White = 7;
    internal const byte VerticalBlankStatus = 0x20;
}
