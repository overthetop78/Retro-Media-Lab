namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class DreamcastLightGunConstants
{
    internal const int Width = 640, Height = 480;
    internal const int AxisMaximum = short.MaxValue, AxisSpan = AxisMaximum * 2;
    internal const int DefaultSensitivity = 200;
    internal const uint SourceReload = 1u << 2, Reload = 1u << 16;
}
