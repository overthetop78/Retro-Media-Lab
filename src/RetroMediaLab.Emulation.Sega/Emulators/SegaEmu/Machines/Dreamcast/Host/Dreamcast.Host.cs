namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastHost(DreamcastEmulator owner)
{
    internal Action? RequestShutdown { get; set; }

    internal void Exit()
    {
        try { owner.GetSh4Executor().Stop(); }
        finally { RequestShutdown?.Invoke(); }
    }
}
