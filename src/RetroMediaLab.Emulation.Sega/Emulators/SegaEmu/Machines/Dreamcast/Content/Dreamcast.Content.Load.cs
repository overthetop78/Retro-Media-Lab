using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal void LoadGame(string? path)
    {
        Init();
        try
        {
            Debug.WriteLine(ErrorMessages.DreamcastLoadingGame(path ?? string.Empty));
            Settings.Content.Reset();

            if (!string.IsNullOrEmpty(path))
            {
                Settings.Content.Path = path;
                var file = HostStorage.GetFileInfo(Settings.Content.Path);
                Settings.Content.FileName = file.Name;
            }

            ConfigurePlatform();
            Sh4.MapDefaultMemory();
            Options.Reset();
            Options.SetPerGameMode(false);
            Reset(true);
            Maple.ClearDigests();

            if (Settings.Content.Path.Length == 0)
            {
                if (!NvMemory.LoadFiles())
                    throw new DreamcastException(ErrorMessages.DreamcastBiosMissing(HostStorage.GetFlashSavePath("", "")));
                DiscSession.Unload();
            }
            else
            {
                string extension = HostStorage.GetFileExtension(Settings.Content.Path);
                if (extension != "elf")
                {
                    if (DiscSession.TryLoad(Settings.Content.Path))
                    {
                        LoadGameSpecificSettings();
                        bool useHle = Options.UseReios.Value;
                        bool loadedHle = useHle
                            ? NvMemory.LoadHle()
                            : !NvMemory.LoadFiles(useHleOnFailure: true);
                        if (loadedHle)
                        {
                            Trace.TraceInformation(ErrorMessages.DreamcastUsingHle());
                            if (!useHle && Options.UseReios.IsReadOnly)
                                Sh4HostNotifications.Notify(ErrorMessages.DreamcastRealBiosRequired(), 15000);
                        }
                    }
                    else
                    {
                        Settings.Content.Path = string.Empty;
                        if (!NvMemory.LoadFiles())
                            throw new DreamcastException(ErrorMessages.MediaRefused());
                        DiscSession.Unload();
                    }
                }
                else
                {
                    NvMemory.LoadHle();
                    DiscSession.Unload();
                }
            }

            Maple.DestroyDevices();
            Maple.CreateDevices();
            AttachSerialPeripherals();


            ConfigureSessionOptions();
            Settings.Input.FastForwardMode = false;
            Events.Broadcast(DreamcastEvent.Start);
            _state = State.Loaded;

        }
        catch
        {
            _state = State.Error;
            throw;
        }
    }

}
