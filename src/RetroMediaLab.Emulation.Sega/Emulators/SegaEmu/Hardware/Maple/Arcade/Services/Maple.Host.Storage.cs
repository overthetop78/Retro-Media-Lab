namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleHostStorage
{
    private static Func<string>? _arcadePath;


    internal static void Configure(Func<string> arcadePath) => _arcadePath = arcadePath;


    internal static string GetArcadeFlashPath() =>
        (_arcadePath ?? throw new InvalidOperationException())();

}
