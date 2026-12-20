using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial void InsertGdRom(string path)
    {
        if (Sh4.Platform.IsArcade)
            return;
        DreamcastDiscDrive.InsertDisk(path);
        DreamcastSettings.Content.Path = path;
        DiscChange();
    }

    internal partial void OpenGdRom()
    {
        if (Sh4.Platform.IsArcade)
            return;
        DreamcastDiscDrive.OpenLid();
        DreamcastSettings.Content.Path = string.Empty;
        DiscChange();
    }

    private static partial void DiscChange()
    {
        DreamcastOptions.Reset();
        DreamcastOptions.Load(false);
        Instance.Holly.GraphicsTerminateCustomTextures();
        if (DreamcastSettings.Content.Path.Length != 0)
        {
            var file = DreamcastHostStorage.GetFileInfo(DreamcastSettings.Content.Path);
            DreamcastSettings.Content.FileName = file.Name;
            LoadGameSpecificSettings();
        }
        else
        {
            DreamcastSettings.Content.Reset();
            DreamcastSettings.Content.Title = BiosTitle;
        }

        if (DreamcastHost.ResetCheats?.Invoke(DreamcastSettings.Content.GameId) == true)
            DreamcastOptions.ScreenStretching.Override(DreamcastConfigurationConstants.WidescreenCheatStretching);
        DreamcastEvents.Broadcast(DreamcastEvent.DiscChange);
    }
}
