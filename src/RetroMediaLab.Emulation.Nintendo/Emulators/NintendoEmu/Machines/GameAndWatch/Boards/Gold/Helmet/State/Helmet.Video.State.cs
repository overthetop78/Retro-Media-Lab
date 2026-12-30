namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet;

internal sealed partial class HelmetBoard
{
    // Description dérivée des segments affichés, recalculable et absente du savestate.
    private readonly record struct HelmetVideoState(bool Clock, int Number, bool Afternoon, bool GameB, int Misses, bool AlarmEnabled, int AlarmSymbol, int Pose, bool DoorOpen, int Tools0, int Tools1, int Tools2, int Tools3, int Tools4);
    private HelmetVideoState _renderedVideo;
    private bool _hasRenderedVideo;
}
