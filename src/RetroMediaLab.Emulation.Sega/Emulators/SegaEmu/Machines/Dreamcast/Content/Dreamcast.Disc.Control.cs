using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal void InsertGdRom(string path)
    {
        if (TryRunOnExecutionOwner(() => InsertGdRom(path))) return;
        try
        {
            DiscSession.InsertDisk(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            Settings.Content.Path = string.Empty;
            DiscChange();
            throw;
        }
        Settings.Content.Path = path;
        DiscChange();
    }

    internal void OpenGdRom()
    {
        if (TryRunOnExecutionOwner(OpenGdRom)) return;
        DiscSession.OpenLid();
        Settings.Content.Path = string.Empty;
        DiscChange();
    }

    private void DiscChange()
    {
        Options.Reset();
        Options.SetPerGameMode(false);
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
        }

        Events.Broadcast(DreamcastEvent.DiscChange);
    }
}
