using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Interfaces;
using ScsiHostAdapterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Constants.ScsiHostAdapterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;

public sealed partial class ScsiHostAdapter
{
    private static readonly JsonSerializerOptions ContextJsonOptions = new() { IncludeFields = true };
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = ScsiHostAdapterConstants.StateVersion,
        TargetData = _targetData,
        PublishedOutputs = _publishedOutputs,
        OutputData = OutputData,
        Select = Select,
        Acknowledge = Acknowledge,
        IrqEnabled = IrqEnabled,
        Irq = Irq,
        ResetAsserted = ResetAsserted,
        TargetSignals = TargetSignals,
    }, ContextJsonOptions);

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context, ContextJsonOptions) ?? throw new InvalidDataException();
        if (s.Version != ScsiHostAdapterConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _targetData = s.TargetData;
        _publishedOutputs = s.PublishedOutputs;
        OutputData = s.OutputData;
        Select = s.Select;
        Acknowledge = s.Acknowledge;
        IrqEnabled = s.IrqEnabled;
        Irq = s.Irq;
        ResetAsserted = s.ResetAsserted;
        TargetSignals = s.TargetSignals;
    }
}
