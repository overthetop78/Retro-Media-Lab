using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class WinchesterController
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = WinchesterDriveConstants.StateVersion,
        host = host.SaveContext(),
        target = target.SaveContext(),
        signals = signals.SaveContext(),
        speeds = speeds,
        clockFraction = clockFraction,
        deferredIdleTicks = deferredIdleTicks,
        canDeferClock = canDeferClock,
        normalSpeedIdle = normalSpeedIdle,
        targetOutputsChanged = targetOutputsChanged,
        initiatorOutputsChanged = initiatorOutputsChanged,
        ClockTicks = ClockTicks,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != WinchesterDriveConstants.StateVersion ||
            s.host is null || !host.CanLoadContext(s.host) ||
            s.target is null || !target.CanLoadContext(s.target) ||
            s.signals is null || !signals.CanLoadContext(s.signals) ||
            s.speeds is null || s.speeds.Length != speeds.Length) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        host.LoadContext(s.host);
        target.LoadContext(s.target);
        signals.LoadContext(s.signals);
        s.speeds.CopyTo(speeds, 0);
        clockFraction = s.clockFraction;
        deferredIdleTicks = s.deferredIdleTicks;
        canDeferClock = s.canDeferClock;
        normalSpeedIdle = s.normalSpeedIdle;
        targetOutputsChanged = s.targetOutputsChanged;
        initiatorOutputsChanged = s.initiatorOutputsChanged;
        ClockTicks = s.ClockTicks;
    }
}
