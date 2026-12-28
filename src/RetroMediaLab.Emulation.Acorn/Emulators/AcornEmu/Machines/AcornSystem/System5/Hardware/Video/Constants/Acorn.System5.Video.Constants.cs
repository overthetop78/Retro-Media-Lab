
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Constants;

internal static class AcornSystem5VideoConstants
{
    internal const int StateVersion = 1;
    internal const int Width = 480;
    internal const int Height = 250;
    internal const int PixelBytes = 4;
    internal const int FrameBytes = Width * Height * PixelBytes;
    internal const int MonochromeRamBytes = 2048;
    internal const int MonochromeRamStart = 0x1000;
    internal const int RelocatedMonochromeRamStart = 0xf000;
    internal const int MonochromeCrtcStart = 0x1840;
    internal const int RelocatedMonochromeCrtcStart = 0xe840;
    internal const int MonochromeCrtcMirror = 0x3e;
    internal const int MonochromeCellPixels = 6;
    internal const int CharacterRomBytes = 2048;
    internal const int PixelLevel = 255;
    internal const byte VerticalBlankStatus = 0x20;
}
