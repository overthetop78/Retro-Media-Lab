namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{

    internal static void MutualExclusion(ref uint keyCode, uint mask)
    {
        if ((keyCode & mask) == 0)
            keyCode |= mask;
    }

}
