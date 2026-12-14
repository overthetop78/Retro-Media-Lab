namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleLink
{
    private static bool _gameStarted;


    protected static bool IsGameStarted => _gameStarted;

}
