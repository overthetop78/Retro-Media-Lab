namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfiguration
{
    private readonly MapleMachine _owner;
    internal MapleConfiguration(MapleMachine owner) => _owner = owner;
    internal static int GetPortCount(MapleDeviceType type) => type switch
    {
        MapleDeviceType.SegaController or MapleDeviceType.SegaControllerXl => 2,
        MapleDeviceType.LightGun or MapleDeviceType.TwinStick or MapleDeviceType.AsciiStick
            or MapleDeviceType.RacingController => 1,
        _ => 0
    };


    internal readonly MapleInputState[] InputState = [new(), new(), new(), new()];

}
