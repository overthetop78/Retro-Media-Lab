namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleArcadeDevices
{
    private readonly MapleMachine _owner;
    internal MapleArcadeDevices(MapleMachine owner) => _owner = owner;
    internal IMapleArcadeDevices? Devices { get; set; }


    internal IMapleArcadeDevices Require() =>
        Devices ?? throw new NotSupportedException(_owner.Settings.Platform.System.ToString());

}
