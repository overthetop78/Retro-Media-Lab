namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal static class LightGun
{
    internal static void ResetAim(Span<short> analog, int port, int width, int height)
    {
        analog[port * 2] = (short)(width / 2);
        analog[port * 2 + 1] = (short)(height / 2);
    }
}
