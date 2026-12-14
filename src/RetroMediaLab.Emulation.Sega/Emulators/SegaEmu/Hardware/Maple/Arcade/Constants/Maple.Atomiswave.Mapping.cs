using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.AtomiswaveKey;




namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfigMap
{

    internal static readonly uint[] AtomiswaveButtons = new uint[32]
    {
        (uint)Button2, (uint)Button1, (uint)Button0, (uint)Start,
        (uint)Up, (uint)Down, (uint)Left, (uint)Right,
        (uint)Button4, (uint)Button4, (uint)Button3, (uint)Coin,
        (uint)Service, (uint)Test, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };


    internal static readonly uint[] AtomiswaveLightGunButtons = new uint[32]
    {
        (uint)Button1, (uint)Button0, (uint)Trigger, (uint)Start,
        (uint)Up, (uint)Down, (uint)Left, (uint)Right,
        (uint)Button4, (uint)Button3, (uint)Button2, (uint)Coin,
        (uint)Service, (uint)Test, 0, 0,
        (uint)Button0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

}
