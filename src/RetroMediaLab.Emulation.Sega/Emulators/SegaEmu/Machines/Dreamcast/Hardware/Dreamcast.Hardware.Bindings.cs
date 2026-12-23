using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void BindHardware(DreamcastHollyHost hollyHost)
    {
        Options.ApplyGraphicsOptions();
        Sh4.BindContent(() => (Settings.Content.Path, Settings.Content.GameId, Settings.Content.FileName));
        _memoryMap.BindHolly(Holly);
        AicaChip.BindHostInputs(new AicaHostInputs(
            () => Sh4.RollbackEnabled,
            static (condition, expression, function, file, line) =>
                Sh4Machine.Verify(condition, expression, function, file, line)));
        Sh4.BindMachine(
            null, null, GetSh4Executor,
            RequestReset, RestartCpu, Host.Exit, Reios.Trap);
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
        NvMemory.Bind(new(
            () => new(
                Options.Region.Value, Options.Language.Value, Options.Broadcast.Value,
                Options.IspUsername.Value),
            HostStorage.FindFlash, HostStorage.GetFlashSavePath,
            flash => Reios.SetFlash(new DreamcastFirmwareFlash(flash)), Reios.Reset));
        Maple.BindHost(() => Options.UsePhysicalVmuMemory.Value, Run);
    }
}
