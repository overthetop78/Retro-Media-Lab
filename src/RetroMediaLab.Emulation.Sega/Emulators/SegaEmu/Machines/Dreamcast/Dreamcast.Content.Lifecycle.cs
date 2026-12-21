using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private const string BiosTitle = "Dreamcast BIOS";

    internal partial void LoadGame(string? path, DreamcastLoadProgress? progress)
    {
        Init();
        try
        {
            Debug.WriteLine($"Loading game {path ?? "(nil)"}");

            if (!string.IsNullOrEmpty(path))
            {
                Settings.Content.Path = path;
                try
                {
                    var file = HostStorage.GetFileInfo(Settings.Content.Path);
                    Settings.Content.FileName = file.Name;
                    if (Settings.Content.Title.Length == 0)
                        Settings.Content.Title = HostStorage.GetFileBasename(file.Name);
                }
                catch (DreamcastStorageException)
                {
                    if (!Settings.Naomi.Slave)
                        throw;
                    Settings.Content.FileName = path;
                }
            }
            else
            {
                Settings.Content.Path = string.Empty;
                Settings.Content.FileName = string.Empty;
            }

            SetPlatform(GetGamePlatform(Settings.Content.FileName));
            Sh4.MapDefaultMemory();
            Options.Reset();
            Options.Load(false);
            Reset(true);
            Settings.Network.Md5.Clear();
            Maple.ClearDigests();

            if (Sh4.Platform.IsConsole)
            {
                if (Settings.Content.Path.Length == 0)
                {
                    if (!FirmwareStorage.LoadFiles())
                        throw new DreamcastException(string.Format(Sh4HostNotifications.Translate("No BIOS file found in {0}"),
                            HostStorage.GetFlashSavePath("", "")));
                    DiscDrive.InitDrive("");
                }
                else
                {
                    string extension = HostStorage.GetFileExtension(Settings.Content.Path);
                    if (extension != "elf")
                    {
                        if (DiscDrive.InitDrive(Settings.Content.Path))
                        {
                            LoadGameSpecificSettings();
                            if (Options.UseReios.Value || !FirmwareStorage.LoadFiles())
                            {
                                FirmwareStorage.LoadHle();
                                Trace.TraceInformation("Did not load BIOS, using reios");
                                if (!Options.UseReios.Value && Options.UseReios.IsReadOnly)
                                    Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("This game requires a real BIOS"), 15000);
                            }
                        }
                        else
                        {
                            Settings.Content.Path = string.Empty;
                            if (!FirmwareStorage.LoadFiles())
                                throw new DreamcastException(Sh4HostNotifications.Translate("This media cannot be loaded"));
                            DiscDrive.InitDrive("");
                        }
                    }
                    else
                    {
                        FirmwareStorage.LoadHle();
                        DiscDrive.InitDrive("");
                    }
                }

                if (Settings.Content.Path.Length == 0)
                    Settings.Content.Title = BiosTitle;
                if (progress is not null)
                    progress.Progress = 1.0f;
            }
            else if (Sh4.Platform.IsArcade)
            {
                Host.RequireArcadeDevices().LoadRom(Settings.Content.Path, Settings.Content.FileName, progress);
                FirmwareStorage.LoadFiles();
                LoadGameSpecificSettings();
                Host.RequireArcadeDevices().LoadBios(path);
            }

            Maple.DestroyDevices();
            Maple.CreateDevices();
            AttachSerialPeripherals();
            if (Sh4.Platform.IsNaomi)
                Host.RequireArcadeDevices().ConfigureEeprom();

            ConfigureSessionAchievements();
            if (Host.ResetCheats?.Invoke(Settings.Content.GameId) == true)
            {
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Widescreen cheat activated"), 2000);
                Options.ScreenStretching.Override(DreamcastConfigurationConstants.WidescreenCheatStretching);
            }
            LoadGameSpecificSettings();
            Host.BeginNetworkHandshake?.Invoke();
            Settings.Input.FastForwardMode = false;
            Events.Broadcast(DreamcastEvent.Start);
            if (Settings.Content.Path.Length != 0)
            {
#if !LIBRETRO
                if (Options.GGPOEnable.Value)
                    StateFiles.Load(-1);
                else if (Options.AutoLoadState.Value
                    && Host.ArcadeDevices?.NetworkSupported != true && !Settings.Naomi.Multiboard)
                    StateFiles.Load(Options.SavestateSlot.Value);
#endif
            }
            if (progress is not null)
            {
#if GDB_SERVER
                if (Options.GDB.Value && Options.GDBWaitForConnection.Value)
                    progress.Label = "Waiting for debugger...";
                else
#endif
                    progress.Label = Sh4HostNotifications.Translate("Starting...");
            }
            _state = State.Loaded;
        }
        catch
        {
            _state = State.Error;
            throw;
        }
    }

    internal partial void UnloadGame()
    {
        try
        {
            Stop();
        }
        catch (Exception)
        {
        }

        if (_state is State.Loaded or State.Error)
        {
#if !LIBRETRO
            if (_state == State.Loaded && Options.AutoSaveState.Value
                && Settings.Content.Path.Length != 0 && !Settings.Naomi.Multiboard
                && !Options.GGPOEnable.Value && Host.ArcadeDevices?.NetworkSupported != true)
                StateFiles.SaveAutomatic(false);
#endif
            try
            {
                Reset(true);
            }
            catch (DreamcastException error)
            {
                Trace.TraceError(error.Message);
            }
            finally
            {
                DetachSerialPeripherals();
            }
            Maple.DestroyDevices(true);
            Options.Reset();
            Options.Load(false);
            Settings.Content.Reset();
            Sh4.Platform.System = Sh4PlatformSystem.Dreamcast;
            Holly.GraphicsTerminateCustomTextures();
            _state = State.Init;
            Events.Broadcast(DreamcastEvent.Terminate);
        }
    }
}
