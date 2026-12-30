namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion;

internal sealed partial class LionBoard
{
    // Description dérivée des segments affichés, recalculable et absente du savestate.
    private readonly record struct LionVideoState(bool Clock, int Number, bool Afternoon, bool GameB, int Misses, bool AlarmEnabled, int AlarmSymbol, int Pose, int RightPose, int Lion0, int Lion1, int Lion2);
    private LionVideoState _renderedVideo;
    private bool _hasRenderedVideo;
}
