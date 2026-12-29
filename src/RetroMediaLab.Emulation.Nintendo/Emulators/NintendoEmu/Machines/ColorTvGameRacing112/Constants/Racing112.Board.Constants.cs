namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants;

internal static class Racing112BoardConstants
{
    internal const int BytesPerPixel = sizeof(uint);
    internal const float AspectRatio = 4f / 3f;
    internal const int SteeringStep = ushort.MaxValue / 120;
    internal const int PointerStep = ushort.MaxValue / 320;
}
