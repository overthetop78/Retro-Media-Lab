using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Acb4000FormatSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatSequencerConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000FormatChannel
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000FieldConstants.StateVersion,
        map = map,
        parameterFlags = parameterFlags,
        parameterFlagCount = parameterFlagCount,
        phase = phase,
        slots = slots,
        slot = slot,
        firstAddress = firstAddress,
        defectCount = defectCount,
        publishedGate = publishedGate,
        nativeData = nativeData,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000FieldConstants.StateVersion ||
            s.map is null || s.map.Length != map.Length ||
            s.parameterFlags is null || s.parameterFlags.Length != parameterFlags.Length) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.map.CopyTo(map, 0);
        s.parameterFlags.CopyTo(parameterFlags, 0);
        parameterFlagCount = s.parameterFlagCount;
        phase = s.phase;
        slots = s.slots;
        slot = s.slot;
        firstAddress = s.firstAddress;
        defectCount = s.defectCount;
        publishedGate = s.publishedGate;
        nativeData = s.nativeData;
    }
}
