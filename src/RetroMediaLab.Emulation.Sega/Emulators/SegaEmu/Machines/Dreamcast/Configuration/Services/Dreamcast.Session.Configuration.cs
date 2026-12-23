namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ConfigureSessionOptions()
    {
        if (Options.GGPOEnable.Value)
            Options.Sh4Clock.Override(DreamcastHardwareConstants.CpuClockMegahertz);
    }

    private void ConfigureSessionFramebuffer()
    {
        if (Options.GGPOEnable.Value && Options.ThreadedRendering.Value)
            Options.EmulateFramebuffer.Override(false);
    }

    private void ConfigureOnlineSession(bool online)
    {
        if (online && Sh4.Platform.IsConsole && Options.Sh4Clock.Value != DreamcastHardwareConstants.CpuClockMegahertz)
        {
            Options.Sh4Clock.Override(DreamcastHardwareConstants.CpuClockMegahertz);
            GetSh4Executor().ResetCache();
        }
    }
}
