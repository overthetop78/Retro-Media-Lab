using System.IO;
using System.Text.Json;
using Aic010ClockConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Constants.Aic010ClockConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services;

internal sealed partial class Aic010Clocks
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic010ClockConstants.StateVersion,
        systemPhase = systemPhase,
        referencePhase = referencePhase,
        pending = pending,
        requestActive = requestActive,
        systemDivider = systemDivider,
        referenceDivider = referenceDivider,
        selectedDivider = selectedDivider,
        outputsDriven = outputsDriven,
        bufferClockRequired = bufferClockRequired,
        peripheralStrobeRequired = peripheralStrobeRequired,
        Control = Control,
        ReferenceSelected = ReferenceSelected,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic010ClockConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        systemPhase = s.systemPhase;
        referencePhase = s.referencePhase;
        pending = s.pending;
        requestActive = s.requestActive;
        systemDivider = s.systemDivider;
        referenceDivider = s.referenceDivider;
        selectedDivider = s.selectedDivider;
        outputsDriven = s.outputsDriven;
        bufferClockRequired = s.bufferClockRequired;
        peripheralStrobeRequired = s.peripheralStrobeRequired;
        Control = s.Control;
        ReferenceSelected = s.ReferenceSelected;
    }
}
