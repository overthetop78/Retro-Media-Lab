using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using Acb4000BusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000Bus
{
    private static readonly JsonSerializerOptions ContextJsonOptions = new() { IncludeFields = true };
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000BusConstants.StateVersion,
        TargetMask = _targetMask,
        SettleTicks = _settleTicks,
        DeskewTicks = _deskewTicks,
        TimeoutTicks = _timeoutTicks,
        TransferredData = _transferredData,
        Select = _select,
        Acknowledge = _acknowledge,
        SelectPending = _selectPending,
        TransferPending = _transferPending,
        WaitingAckLow = _waitingAckLow,
        Delay = _delay,
        Timeout = _timeout,
        ProtocolBusy = _protocolBusy,
        ManualBusy = _manualBusy,
        ManualSelect = _manualSelect,
        ManualDataEnabled = _manualDataEnabled,
        ManualData = _manualData,
        ProtocolData = _protocolData,
        InitiatorData = _initiatorData,
        DmaControlsData = _dmaControlsData,
        PublishedOutputs = _publishedOutputs,
        Phase = Phase,
        Request = Request,
        Attention = Attention,
        ResetAsserted = ResetAsserted,
        TimedOut = TimedOut,
        TransferCompleted = TransferCompleted,
    }, ContextJsonOptions);

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context, ContextJsonOptions) ?? throw new InvalidDataException();
        if (s.Version != Acb4000BusConstants.StateVersion ||
            s.TargetMask != _targetMask ||
            s.SettleTicks != _settleTicks ||
            s.DeskewTicks != _deskewTicks ||
            s.TimeoutTicks != _timeoutTicks) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _transferredData = s.TransferredData;
        _select = s.Select;
        _acknowledge = s.Acknowledge;
        _selectPending = s.SelectPending;
        _transferPending = s.TransferPending;
        _waitingAckLow = s.WaitingAckLow;
        _delay = s.Delay;
        _timeout = s.Timeout;
        _protocolBusy = s.ProtocolBusy;
        _manualBusy = s.ManualBusy;
        _manualSelect = s.ManualSelect;
        _manualDataEnabled = s.ManualDataEnabled;
        _manualData = s.ManualData;
        _protocolData = s.ProtocolData;
        _initiatorData = s.InitiatorData;
        _dmaControlsData = s.DmaControlsData;
        _publishedOutputs = s.PublishedOutputs;
        Phase = s.Phase;
        Request = s.Request;
        Attention = s.Attention;
        ResetAsserted = s.ResetAsserted;
        TimedOut = s.TimedOut;
        TransferCompleted = s.TransferCompleted;
    }
}
