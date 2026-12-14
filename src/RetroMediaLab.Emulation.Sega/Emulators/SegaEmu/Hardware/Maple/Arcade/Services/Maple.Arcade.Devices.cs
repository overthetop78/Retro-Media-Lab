namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleArcadeDevices
{
    internal static IMapleArcadeDevices? Devices { get; set; }


    internal static IMapleArcadeDevices Require() =>
        Devices ?? throw new NotSupportedException(MapleSettings.Platform.System.ToString());

}
