namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal static partial class Smash
{


    internal static byte Read(ushort buttons)
    {
        int data =
            (buttons & Up) != 0 ? 9 :
            (buttons & DownRight) != 0 ? 13 :
            (buttons & Down) != 0 ? 2 :
            (buttons & UpLeft) != 0 ? 6 :
            (buttons & DownLeft) != 0 ? 3 :
            (buttons & Center) != 0 ? 7 :
            (buttons & Left) != 0 ? 10 :
            (buttons & Right) != 0 ? 14 :
            (buttons & UpRight) != 0 ? 11 :
            IdleResponse;

        return (byte)(data | Th);
    }
}
