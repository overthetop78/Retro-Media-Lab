namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal enum DreamcastEvent
{
    Start,
    Pause,
    Resume,
    Terminate,
    LoadState,
    VBlank,
    Network,
    DiscChange,
    LocaleChange,
    Max = LocaleChange
}
