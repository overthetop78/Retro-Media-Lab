using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void BindHardware(DreamcastHollyHost hollyHost)
    {
        Options.ApplyGraphicsOptions();
        _memoryMap.BindHolly(Holly);
        AicaChip.BindHostInputs(new AicaHostInputs(
            () => Sh4.RollbackEnabled,
            version => Sh4.Platform.System == Sh4PlatformSystem.Atomiswave &&
                version < DreamcastStateCompatibilityConstants.AtomiswaveAudioRamLayoutVersion
                ? DreamcastStateCompatibilityConstants.LegacyAtomiswaveAudioRamPadding : 0,
            static (condition, expression, function, file, line) =>
                Sh4Machine.Verify(condition, expression, function, file, line)));
        Sh4.BindMachine(
            BoardSerialIds.WriteBoardId, BoardSerialIds.ReadBoardId, GetSh4Executor,
            () => Settings.Aica.MuteAudio,
            () => Settings.Input.FastForwardMode,
            RequestReset, RestartCpu, () =>
            {
                GetSh4Executor().Stop();
                Host.RequestShutdown?.Invoke();
            }, Reios.Trap);
        Holly.GraphicsBind(VBlank, () => GetSh4Executor().Stop());
        Holly.GraphicsBindClock(hollyHost, Sh4.GetClockCycles);
        HostStorage.BindGraphicsStorage(Holly);
        Maple.Settings.BindGraphicsPointingInput(Holly);
        Holly.GraphicsBindHostInputs(new HollyGraphicsHostInputs(
            () => Settings.Input.FastForwardMode,
            () => Sh4.Content.GameId,
            () => Sh4.Content.Path,
            Sh4.GetWritableDataPath,
            Sh4HostNotifications.Translate,
            Sh4Machine.EnterHostFloatingPointMode,
            Sh4.RestoreGuestFloatingPointMode));
        Holly.GraphicsBindDiagnostics(
            static (condition, expression, function, file, line) =>
                Sh4Machine.Verify(condition, expression, function, file, line),
            static (reason, function, file, line) => Sh4Machine.Die(reason, function, file, line));
        FirmwareStorage.Bind(new(
            () => new(
                Options.Region.Value, Options.Language.Value, Options.Broadcast.Value,
                Options.IspUsername.Value, Settings.Content.FileName, Settings.Content.GameId,
                Options.MultiboardSlaves.Value, Settings.Naomi.Slave,
                Settings.Naomi.DrivingSimSlave != 0, Options.GGPOEnable.Value,
                Settings.Network.Md5.Bios, Settings.Network.Md5.NvMemory,
                Settings.Network.Md5.NvMemory2),
            HostStorage.FindFlash, HostStorage.GetFlashSavePath,
            HostStorage.GetArcadeFlashPath, HostStorage.GetFileBasename, DreamcastResources.Load,
            Reios.SetFlash, Reios.Reset));
        Maple.BindHost(() => Options.UsePhysicalVmuMemory.Value, Run);
    }
}
