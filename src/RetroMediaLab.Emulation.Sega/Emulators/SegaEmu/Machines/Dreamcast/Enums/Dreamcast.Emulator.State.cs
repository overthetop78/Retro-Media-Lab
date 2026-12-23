namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private enum State
    {
        Uninitialized = 0,
        Init,
        Loaded,
        Running,
        Error,
        Terminated
    }
}
