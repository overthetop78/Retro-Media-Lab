namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleConfiguration
{
    internal static int GetPortCount(MapleDeviceType type) => type switch
    {
        MapleDeviceType.SegaController or MapleDeviceType.SegaControllerXl => 2,
        MapleDeviceType.LightGun or MapleDeviceType.TwinStick or MapleDeviceType.AsciiStick
            or MapleDeviceType.RacingController => 1,
        _ => 0
    };


    internal static readonly MapleInputState[] InputState = [new(), new(), new(), new()];

}
