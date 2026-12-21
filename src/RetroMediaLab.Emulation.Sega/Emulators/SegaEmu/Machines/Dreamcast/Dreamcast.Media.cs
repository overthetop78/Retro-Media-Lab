using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial void InsertGdRom(string path)
    {
        if (Sh4.Platform.IsArcade)
            return;
        DiscDrive.InsertDisk(path);
        Settings.Content.Path = path;
        DiscChange();
    }

    internal partial void OpenGdRom()
    {
        if (Sh4.Platform.IsArcade)
            return;
        DiscDrive.OpenLid();
        Settings.Content.Path = string.Empty;
        DiscChange();
    }

    private partial void DiscChange()
    {
        Options.Reset();
        Options.Load(false);
        Holly.GraphicsTerminateCustomTextures();
        if (Settings.Content.Path.Length != 0)
        {
            var file = HostStorage.GetFileInfo(Settings.Content.Path);
            Settings.Content.FileName = file.Name;
            LoadGameSpecificSettings();
        }
        else
        {
            Settings.Content.Reset();
            Settings.Content.Title = BiosTitle;
        }

        if (Host.ResetCheats?.Invoke(Settings.Content.GameId) == true)
            Options.ScreenStretching.Override(DreamcastConfigurationConstants.WidescreenCheatStretching);
        Events.Broadcast(DreamcastEvent.DiscChange);
    }
}
