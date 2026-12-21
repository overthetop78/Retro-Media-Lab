namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ConfigureSessionOptions()
    {
        if (Options.GGPOEnable.Value || Settings.RaHardcoreMode)
            Options.Sh4Clock.Override(DreamcastHardwareDescription.CpuClockMegahertz);
        if (Settings.RaHardcoreMode)
        {
            Options.WidescreenGameHacks.Override(false);
            Options.DynarecEnabled.Override(true);
        }
    }

    private void ConfigureSessionAchievements()
    {
#if USE_RACHIEVEMENTS
        if (Options.GGPOEnable.Value)
            Options.EnableAchievements.Override(false);
        Settings.RaHardcoreMode = Options.EnableAchievements.Value
            && Options.AchievementsHardcoreMode.Value && Host.ArcadeDevices?.NetworkSupported != true;
#endif
    }

    private void ConfigureSessionFramebuffer()
    {
        if (Options.GGPOEnable.Value && Options.ThreadedRendering.Value)
            Options.EmulateFramebuffer.Override(false);
    }

    private void ConfigureOnlineSession(bool online)
    {
        if (online && Sh4.Platform.IsConsole && Options.Sh4Clock.Value != DreamcastHardwareDescription.CpuClockMegahertz)
        {
            Options.Sh4Clock.Override(DreamcastHardwareDescription.CpuClockMegahertz);
            GetSh4Executor().ResetCache();
        }
    }
}
