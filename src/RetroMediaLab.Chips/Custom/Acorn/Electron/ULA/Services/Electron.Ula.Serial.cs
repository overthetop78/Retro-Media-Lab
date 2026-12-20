using ElectronUlaConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronUlaConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

public sealed partial class ElectronUla
{
    private byte _received;
    private int _transmitBits;
    private bool _transmitSynchronized;
    private int _transmitFrame;
    private bool _outputLevel;
    private bool _lastInputLevel;
    private bool _haveInputEdge;
    private int _receiveStep = -1;
    private int _receivePhase;
    private int _carrierPhase;
    private int _carrierBits;
    private bool _carrierReported;
    private bool _receiveMark;

    private void ResetSerial()
    {
        _received = 0;
        _transmitBits = _transmitFrame = 0;
        _transmitSynchronized = false;
        _outputLevel = false;
        ResetReceiver();
    }

    private void ResetReceiver()
    {
        _receiveStep = -1;
        _receivePhase = _carrierPhase = _carrierBits = 0;
        _carrierReported = false;
        _receiveMark = false;
        _lastInputLevel = _haveInputEdge = false;
    }

    private void TickSerial()
    {
        if (_comms == ElectronUlaConstants.TapeOutputMode)
        {
            TickTransmitter();
            return;
        }
        if (_comms == ElectronUlaConstants.SoundMode)
        {
            TickTransmitCounter(_commsCounter.TickSound(), shiftData: false);
            if (_commsCounter.ReceiveClockEdge) TickReceiveCounter(_receiveMark);
        }
        _tape.SetOutputLevel(false);
        // Selecting another source does not assert the receiver reset pins.
        // In unused mode there are no counter clocks: preserve the entire receive phase.
        if (_comms != ElectronUlaConstants.TapeInputMode) return;
        // Media presence belongs to the transport, not the receiver reset circuit.
        // An absent signal presents a stable low comparator level.
        var quietPhase = _commsCounter.TickInput();
        var level = _tape.InputPresent && _tape.InputLevel;
        if (level != _lastInputLevel)
        {
            var period = _commsCounter.TakeInputPeriod();
            if (_haveInputEdge) ReceivePeriod(period);
            _haveInputEdge = true;
        }
        else if (quietPhase) TickReceiveCounter(_receiveMark);
        _lastInputLevel = level;
    }

    private void TickTransmitter()
    {
        if (_transmitBits == 0) _status |= ElectronUlaConstants.TransmitEmptyInterrupt;

        TickTransmitCounter(_commsCounter.TickOutput(), shiftData: true);
        if (_commsCounter.ReceiveClockEdge) TickReceiveCounter(_receiveMark);
        var mark = _transmitBits == 0 || !_transmitSynchronized || (_transmitFrame & 1) != 0;
        _outputLevel = mark ? _commsCounter.MarkLevel : _commsCounter.SpaceLevel;
        _tape.SetOutputLevel(_outputLevel);
    }

    private void TickTransmitCounter(bool frameClock, bool shiftData)
    {
        if (!frameClock || _transmitBits == 0) return;
        if (!_transmitSynchronized) _transmitSynchronized = true;
        else
        {
            // The start cell is separate from DREG. Data shifts only in output mode.
            if (_transmitBits == ElectronUlaConstants.TapeFrameBits || shiftData) _transmitFrame >>= 1;
            _transmitBits--;
            if (_transmitBits == ElectronUlaConstants.TapeTransmitReadyBits) _status |= ElectronUlaConstants.TransmitEmptyInterrupt;
        }
    }

    private void LoadTransmitter(byte value)
    {
        _transmitFrame = (value << ElectronUlaConstants.TapeFirstDataPosition) | (1 << ElectronUlaConstants.TapeStopBitPosition);
        _transmitBits = ElectronUlaConstants.TapeFrameBits;
        _transmitSynchronized = false;
        _status &= unchecked((byte)~ElectronUlaConstants.TransmitEmptyInterrupt);
    }

    private void ReceivePeriod(int period)
    {
        var mark = period < ElectronUlaConstants.TapePeriodThreshold;
        _receiveMark = mark;
        var clocks = mark ? ElectronUlaConstants.CommsCounterStep : ElectronUlaConstants.TapeReceiveMidpoint;
        if (_receiveStep < 0)
        {
            if (mark)
            {
                if (++_carrierPhase < ElectronUlaConstants.TapeMarkPeriodsPerBit) return;
                _carrierPhase = 0;
                if (!_carrierReported && ++_carrierBits >= ElectronUlaConstants.TapeCarrierBits)
                {
                    _carrierReported = true;
                    _status |= ElectronUlaConstants.HighToneInterrupt;
                    _status &= unchecked((byte)~ElectronUlaConstants.ReceiveFullInterrupt);
                }
                return;
            }
            else
            {
                _receiveStep = 0;
                _receivePhase = _carrierPhase = _carrierBits = 0;
                _carrierReported = false;
            }
        }

        for (var clock = 0; clock < clocks; clock++) TickReceiveCounter(mark);
    }

    private void TickReceiveCounter(bool mark)
    {
        if (_receiveStep < 0)
        {
            if (mark) return;
            _receiveStep = 0;
            _receivePhase = _carrierPhase = _carrierBits = 0;
            _carrierReported = false;
        }
        _receivePhase = (_receivePhase + ElectronUlaConstants.CommsCounterStep) & ElectronUlaConstants.TapeReceivePhaseMask;
        if (_receivePhase != ElectronUlaConstants.TapeReceiveMidpoint) return;
        if (_receiveStep == ElectronUlaConstants.TapeReceiveStartAndDataBits)
        {
            if (mark)
            {
                // Stop and carrier leave CD intact and hold the phase counter rearmed.
                _receiveStep = -1;
                _receivePhase = 0;
                return;
            }
            // A low stop is also the next start; it must pass through CD.
            _receiveStep = 0;
        }
        if (_receiveStep == 0) _status &= unchecked((byte)~ElectronUlaConstants.ReceiveFullInterrupt);
        _received = (byte)((_received >> ElectronUlaConstants.TapeReceiveShift) | (mark ? ElectronUlaConstants.TapeReceiveHighBit : 0));
        if (++_receiveStep == ElectronUlaConstants.TapeReceiveStartAndDataBits) _status |= ElectronUlaConstants.ReceiveFullInterrupt;
    }
}
