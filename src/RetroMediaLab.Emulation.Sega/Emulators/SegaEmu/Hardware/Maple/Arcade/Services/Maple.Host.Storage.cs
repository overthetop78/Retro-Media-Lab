namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleHostStorage
{
    private Func<string>? _arcadePath;


    internal void Configure(Func<string> arcadePath) => _arcadePath = arcadePath;


    internal string GetArcadeFlashPath() =>
        (_arcadePath ?? throw new InvalidOperationException())();

}
