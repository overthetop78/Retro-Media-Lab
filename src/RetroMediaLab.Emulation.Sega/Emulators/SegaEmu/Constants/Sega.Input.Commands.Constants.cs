namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class SegaInputCommandValues
{
    internal const float Pressed = .5f;
    internal const int AnalogRange = 65534, AnalogCenter = 32767;
    internal const int ByteShift = 8, ByteCenter = 32768, ByteMaximum = 255;
    internal const int TrackballMaximumStep = ByteMaximum / 2;
    internal const uint AnalogHostDevice = 5, SecondaryStick = 1, HorizontalAxis = 0, VerticalAxis = 1;
    internal const int PicoLeft = 60, PicoRight = 380, PicoTop = 508, PicoBottom = 759, PicoStorywareOffset = 252, PicoPageMask = 7;
    internal const int TerebiMaximum = 250;
    internal static readonly ushort[] SmashZones = [4, 2, 1, 32, 16, 8, 256, 128, 64];
}
