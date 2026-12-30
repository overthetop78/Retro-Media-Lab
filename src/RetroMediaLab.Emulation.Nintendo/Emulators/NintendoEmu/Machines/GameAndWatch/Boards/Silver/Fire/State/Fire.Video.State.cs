namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire;

internal sealed partial class FireBoard
{
    // Cache dérivé de la dernière image produite ; absent du savestate.
    private readonly record struct FireVideoState(bool Clock, int Number, int Pose, int Flame,
        uint Jumpers, int Misses, int FallenLane, bool AmbulanceLight);
    private FireVideoState _renderedVideo;
    private bool _hasRenderedVideo;
}
