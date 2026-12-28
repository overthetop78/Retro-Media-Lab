using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000BusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using Acb4000PositioningConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PositioningConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000Positioning
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000BusConstants.StateVersion,
        clockRate = clockRate,
        period = period,
        delay = delay,
        remaining = remaining,
        calibrating = calibrating,
        Phase = Phase,
        StepIssued = StepIssued,
        DirectionIn = DirectionIn,
        Error = Error,
        IssuedSteps = IssuedSteps,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000BusConstants.StateVersion ||
            s.clockRate != clockRate) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        period = s.period;
        delay = s.delay;
        remaining = s.remaining;
        calibrating = s.calibrating;
        Phase = s.Phase;
        StepIssued = s.StepIssued;
        DirectionIn = s.DirectionIn;
        Error = s.Error;
        IssuedSteps = s.IssuedSteps;
    }
}
