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
        DreamcastOptions.ApplyGraphicsOptions();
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
            static () => DreamcastSettings.Aica.MuteAudio,
            static () => DreamcastSettings.Input.FastForwardMode,
            RequestReset, RestartCpu, () =>
            {
                GetSh4Executor().Stop();
                DreamcastHost.RequestShutdown?.Invoke();
            }, DreamcastReios.Trap);
        Holly.GraphicsBind(VBlank, () => GetSh4Executor().Stop());
        Holly.GraphicsBindClock(hollyHost, Sh4.GetClockCycles);
        DreamcastHostStorage.BindGraphicsStorage(Holly);
        MapleSettings.BindGraphicsPointingInput(Holly);
        Holly.GraphicsBindHostInputs(new HollyGraphicsHostInputs(
            static () => DreamcastSettings.Input.FastForwardMode,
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
        DreamcastFirmwareStorage.Bind(new(
            static () => new(
                DreamcastOptions.Region.Value, DreamcastOptions.Language.Value, DreamcastOptions.Broadcast.Value,
                DreamcastOptions.IspUsername.Value, DreamcastSettings.Content.FileName, DreamcastSettings.Content.GameId,
                DreamcastOptions.MultiboardSlaves.Value, DreamcastSettings.Naomi.Slave,
                DreamcastSettings.Naomi.DrivingSimSlave != 0, DreamcastOptions.GGPOEnable.Value,
                DreamcastSettings.Network.Md5.Bios, DreamcastSettings.Network.Md5.NvMemory,
                DreamcastSettings.Network.Md5.NvMemory2),
            DreamcastHostStorage.FindFlash, DreamcastHostStorage.GetFlashSavePath,
            DreamcastHostStorage.GetArcadeFlashPath, DreamcastHostStorage.GetFileBasename, DreamcastResources.Load,
            DreamcastReios.SetFlash, DreamcastReios.Reset));
        MapleMachine.BindHost(static () => DreamcastOptions.UsePhysicalVmuMemory.Value, Run);
    }
}
