using System.IO;
using System.Text.Json;
using Mos6551ContextConstants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Constants.Mos6551ContextConstants;

namespace RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Services;

public sealed partial class Mos6551
{
    public byte[] SaveContext()
    {
        return JsonSerializer.SerializeToUtf8Bytes(new ContextState
        {
            Signature = Mos6551ContextConstants.Signature,
            Version = Mos6551ContextConstants.Version,
            ClockPhase = _clockPhase,
            ClockPeriod = _clockPeriod,
            Divider = _divider,
            InternalReceiveClock = _internalReceiveClock,
            InternalClockHigh = _internalClockHigh,
            ExternalReceiveClock = _externalReceiveClock,
            ExternalTransmitClock = _externalTransmitClock,
            ExternalTransmitEdges = _externalTransmitEdges,
            TicksPerSecond = _ticksPerSecond,
            CrystalClock = _crystalClock,
            ResetCommand = _resetCommand,
            Command = _command,
            Control = _control,
            Status = _status,
            ReceiveData = _receiveData,
            TransmitData = _transmitData,
            Interrupts = _interrupts,
            Cts = _cts,
            Dsr = _dsr,
            Dcd = _dcd,
            Rxd = _rxd,
            Txd = _txd,
            ResetHeld = _resetHeld,
            Enabled = _enabled,
            ReceiveInterrupt = _receiveInterrupt,
            TransmitInterrupt = _transmitInterrupt,
            Echo = _echo,
            Break = _break,
            DataBits = _dataBits,
            Parity = _parity,
            StopTicks = _stopTicks,
            ReceiveStep = _receiveStep,
            ReceiveTicks = _receiveTicks,
            ReceiveValue = _receiveValue,
            ReceiveParity = _receiveParity,
            ReceiveParityError = _receiveParityError,
            ReceiveWaitMark = _receiveWaitMark,
            EchoHistory = _echoHistory,
            EchoDelayedRxd = _echoDelayedRxd,
            EchoAwaitStart = _echoAwaitStart,
            TransmitState = _transmitState,
            TransmitOutput = _transmitOutput,
            TransmitShift = _transmitShift,
            TransmitTicks = _transmitTicks,
            TransmitStep = _transmitStep,
            TransmitParity = _transmitParity,
            BreakPending = _breakPending,
            PendingTransmitInterrupt = _pendingTransmitInterrupt,
            Rts = Rts,
            ReceiveClockOutput = ReceiveClockOutput,
        });
    }

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidDataException or OverflowException)
        { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Signature != Mos6551ContextConstants.Signature || s.Version != Mos6551ContextConstants.Version ||
            s.TicksPerSecond != _ticksPerSecond ||
            s.CrystalClock != _crystalClock ||
            s.ResetCommand != _resetCommand ||
            !Enum.IsDefined(s.TransmitState) ||
            !Enum.IsDefined(s.TransmitOutput) ||
            s.DataBits < 5 || s.DataBits > 8 ||
            s.ClockPhase < 0 ||
            s.ClockPeriod < 0 ||
            s.ReceiveTicks < 0 ||
            s.TransmitTicks < 0 ||
            s.ReceiveStep < -1 || s.ReceiveStep > 12 ||
            s.TransmitStep < 0 || s.TransmitStep > 8)
            throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _clockPhase = s.ClockPhase;
        _clockPeriod = s.ClockPeriod;
        _divider = s.Divider;
        _internalReceiveClock = s.InternalReceiveClock;
        _internalClockHigh = s.InternalClockHigh;
        _externalReceiveClock = s.ExternalReceiveClock;
        _externalTransmitClock = s.ExternalTransmitClock;
        _externalTransmitEdges = s.ExternalTransmitEdges;
        _command = s.Command;
        _control = s.Control;
        _status = s.Status;
        _receiveData = s.ReceiveData;
        _transmitData = s.TransmitData;
        _interrupts = s.Interrupts;
        _cts = s.Cts;
        _dsr = s.Dsr;
        _dcd = s.Dcd;
        _rxd = s.Rxd;
        _txd = s.Txd;
        _resetHeld = s.ResetHeld;
        _enabled = s.Enabled;
        _receiveInterrupt = s.ReceiveInterrupt;
        _transmitInterrupt = s.TransmitInterrupt;
        _echo = s.Echo;
        _break = s.Break;
        _dataBits = s.DataBits;
        _parity = s.Parity;
        _stopTicks = s.StopTicks;
        _receiveStep = s.ReceiveStep;
        _receiveTicks = s.ReceiveTicks;
        _receiveValue = s.ReceiveValue;
        _receiveParity = s.ReceiveParity;
        _receiveParityError = s.ReceiveParityError;
        _receiveWaitMark = s.ReceiveWaitMark;
        _echoHistory = s.EchoHistory;
        _echoDelayedRxd = s.EchoDelayedRxd;
        _echoAwaitStart = s.EchoAwaitStart;
        _transmitState = s.TransmitState;
        _transmitOutput = s.TransmitOutput;
        _transmitShift = s.TransmitShift;
        _transmitTicks = s.TransmitTicks;
        _transmitStep = s.TransmitStep;
        _transmitParity = s.TransmitParity;
        _breakPending = s.BreakPending;
        _pendingTransmitInterrupt = s.PendingTransmitInterrupt;
        Rts = s.Rts;
        ReceiveClockOutput = s.ReceiveClockOutput;
        // Restore levels without synthesizing edges on connected devices.
    }
}
