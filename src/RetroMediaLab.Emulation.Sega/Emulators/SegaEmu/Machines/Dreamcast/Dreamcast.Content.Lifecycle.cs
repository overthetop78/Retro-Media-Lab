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
                DreamcastSettings.Content.Path = path;
                try
                {
                    var file = DreamcastHostStorage.GetFileInfo(DreamcastSettings.Content.Path);
                    DreamcastSettings.Content.FileName = file.Name;
                    if (DreamcastSettings.Content.Title.Length == 0)
                        DreamcastSettings.Content.Title = DreamcastHostStorage.GetFileBasename(file.Name);
                }
                catch (DreamcastStorageException)
                {
                    if (!DreamcastSettings.Naomi.Slave)
                        throw;
                    DreamcastSettings.Content.FileName = path;
                }
            }
            else
            {
                DreamcastSettings.Content.Path = string.Empty;
                DreamcastSettings.Content.FileName = string.Empty;
            }

            SetPlatform(GetGamePlatform(DreamcastSettings.Content.FileName));
            Sh4.MapDefaultMemory();
            DreamcastOptions.Reset();
            DreamcastOptions.Load(false);
            Reset(true);
            DreamcastSettings.Network.Md5.Clear();
            MapleMachine.ClearDigests();

            if (Sh4.Platform.IsConsole)
            {
                if (DreamcastSettings.Content.Path.Length == 0)
                {
                    if (!DreamcastFirmwareStorage.LoadFiles())
                        throw new DreamcastException(string.Format(Sh4HostNotifications.Translate("No BIOS file found in {0}"),
                            DreamcastHostStorage.GetFlashSavePath("", "")));
                    DreamcastDiscDrive.InitDrive("");
                }
                else
                {
                    string extension = DreamcastHostStorage.GetFileExtension(DreamcastSettings.Content.Path);
                    if (extension != "elf")
                    {
                        if (DreamcastDiscDrive.InitDrive(DreamcastSettings.Content.Path))
                        {
                            LoadGameSpecificSettings();
                            if (DreamcastOptions.UseReios.Value || !DreamcastFirmwareStorage.LoadFiles())
                            {
                                DreamcastFirmwareStorage.LoadHle();
                                Trace.TraceInformation("Did not load BIOS, using reios");
                                if (!DreamcastOptions.UseReios.Value && DreamcastOptions.UseReios.IsReadOnly)
                                    Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("This game requires a real BIOS"), 15000);
                            }
                        }
                        else
                        {
                            DreamcastSettings.Content.Path = string.Empty;
                            if (!DreamcastFirmwareStorage.LoadFiles())
                                throw new DreamcastException(Sh4HostNotifications.Translate("This media cannot be loaded"));
                            DreamcastDiscDrive.InitDrive("");
                        }
                    }
                    else
                    {
                        DreamcastFirmwareStorage.LoadHle();
                        DreamcastDiscDrive.InitDrive("");
                    }
                }

                if (DreamcastSettings.Content.Path.Length == 0)
                    DreamcastSettings.Content.Title = BiosTitle;
                if (progress is not null)
                    progress.Progress = 1.0f;
            }
            else if (Sh4.Platform.IsArcade)
            {
                DreamcastHost.RequireArcadeDevices().LoadRom(DreamcastSettings.Content.Path, DreamcastSettings.Content.FileName, progress);
                DreamcastFirmwareStorage.LoadFiles();
                LoadGameSpecificSettings();
                DreamcastHost.RequireArcadeDevices().LoadBios(path);
            }

            MapleMachine.DestroyDevices();
            MapleMachine.CreateDevices();
            AttachSerialPeripherals();
            if (Sh4.Platform.IsNaomi)
                DreamcastHost.RequireArcadeDevices().ConfigureEeprom();

            ConfigureSessionAchievements();
            if (DreamcastHost.ResetCheats?.Invoke(DreamcastSettings.Content.GameId) == true)
            {
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Widescreen cheat activated"), 2000);
                DreamcastOptions.ScreenStretching.Override(DreamcastConfigurationConstants.WidescreenCheatStretching);
            }
            LoadGameSpecificSettings();
            DreamcastHost.BeginNetworkHandshake?.Invoke();
            DreamcastSettings.Input.FastForwardMode = false;
            DreamcastEvents.Broadcast(DreamcastEvent.Start);
            if (DreamcastSettings.Content.Path.Length != 0)
            {
#if !LIBRETRO
                if (DreamcastOptions.GGPOEnable.Value)
                    DreamcastStateFiles.Load(-1);
                else if (DreamcastOptions.AutoLoadState.Value
                    && DreamcastHost.ArcadeDevices?.NetworkSupported != true && !DreamcastSettings.Naomi.Multiboard)
                    DreamcastStateFiles.Load(DreamcastOptions.SavestateSlot.Value);
#endif
            }
            if (progress is not null)
            {
#if GDB_SERVER
                if (DreamcastOptions.GDB.Value && DreamcastOptions.GDBWaitForConnection.Value)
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
            if (_state == State.Loaded && DreamcastOptions.AutoSaveState.Value
                && DreamcastSettings.Content.Path.Length != 0 && !DreamcastSettings.Naomi.Multiboard
                && !DreamcastOptions.GGPOEnable.Value && DreamcastHost.ArcadeDevices?.NetworkSupported != true)
                DreamcastStateFiles.SaveAutomatic(false);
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
            MapleMachine.DestroyDevices(true);
            DreamcastOptions.Reset();
            DreamcastOptions.Load(false);
            DreamcastSettings.Content.Reset();
            Sh4.Platform.System = Sh4PlatformSystem.Dreamcast;
            Holly.GraphicsTerminateCustomTextures();
            _state = State.Init;
            DreamcastEvents.Broadcast(DreamcastEvent.Terminate);
        }
    }
}
