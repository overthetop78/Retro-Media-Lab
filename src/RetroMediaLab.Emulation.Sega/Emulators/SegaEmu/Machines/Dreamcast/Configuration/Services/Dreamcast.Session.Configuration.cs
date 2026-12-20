namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private static void ConfigureSessionOptions()
    {
        if (DreamcastOptions.GGPOEnable.Value || DreamcastSettings.RaHardcoreMode)
            DreamcastOptions.Sh4Clock.Override(DreamcastHardwareDescription.CpuClockMegahertz);
        if (DreamcastSettings.RaHardcoreMode)
        {
            DreamcastOptions.WidescreenGameHacks.Override(false);
            DreamcastOptions.DynarecEnabled.Override(true);
        }
    }

    private static void ConfigureSessionAchievements()
    {
#if USE_RACHIEVEMENTS
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastOptions.EnableAchievements.Override(false);
        DreamcastSettings.RaHardcoreMode = DreamcastOptions.EnableAchievements.Value
            && DreamcastOptions.AchievementsHardcoreMode.Value && DreamcastHost.ArcadeDevices?.NetworkSupported != true;
#endif
    }

    private static void ConfigureSessionFramebuffer()
    {
        if (DreamcastOptions.GGPOEnable.Value && DreamcastOptions.ThreadedRendering.Value)
            DreamcastOptions.EmulateFramebuffer.Override(false);
    }

    private void ConfigureOnlineSession(bool online)
    {
        if (online && Sh4.Platform.IsConsole && DreamcastOptions.Sh4Clock.Value != DreamcastHardwareDescription.CpuClockMegahertz)
        {
            DreamcastOptions.Sh4Clock.Override(DreamcastHardwareDescription.CpuClockMegahertz);
            GetSh4Executor().ResetCache();
        }
    }
}
