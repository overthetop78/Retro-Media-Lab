namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole;

internal sealed partial class ManholeBoard
{
    // Description dérivée des segments affichés, recalculable et absente du savestate.
    private readonly record struct ManholeVideoState(bool Clock, int Number, bool Afternoon, bool GameB, int Misses, bool AlarmEnabled, int AlarmSymbol, int Pose, int UpperRunners, int LowerRunners, int Fallen);
    private ManholeVideoState _renderedVideo;
    private bool _hasRenderedVideo;
}
