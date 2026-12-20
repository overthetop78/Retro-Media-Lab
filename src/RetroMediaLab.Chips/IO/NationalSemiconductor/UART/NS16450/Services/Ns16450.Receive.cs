using Ns16450Constants = RetroMediaLab.Chips.IO.NationalSemiconductor.UART.NS16450.Constants.Ns16450Constants;

namespace RetroMediaLab.Chips.IO.NationalSemiconductor.UART.NS16450.Services;

public sealed partial class Ns16450
{
    private bool _rxd = true;
    private int _receiveStage = Ns16450Constants.IdleReceive;
    private int _receiveTicks;
    private int _receiveValue;
    private byte _receiveControl;
    private bool _receiveParityError;
    private bool _receiveBreak;
    private int _lowTicks;
    private int _lowFrameTicks;
    private int _markTicks;
    private int _receiveInterruptTicks;
    private byte _receiveInterruptStatus;
    private byte _pendingReceiveInterruptStatus;

    private void ClearReceiveInterrupt(byte mask)
    {
        _receiveInterruptStatus &= unchecked((byte)~mask);
        _pendingReceiveInterruptStatus &= unchecked((byte)~mask);
    }

    private void ScheduleReceiveInterrupt(byte status)
    {
        _pendingReceiveInterruptStatus |= status;
        _receiveInterruptTicks = Ns16450Constants.ReceiveInterruptDelay;
    }

    private void ReceiveClock()
    {
        if (_receiveInterruptTicks != 0 && --_receiveInterruptTicks == 0)
        {
            _receiveInterruptStatus |= _pendingReceiveInterruptStatus;
            _pendingReceiveInterruptStatus = 0;
            UpdateInterrupt();
            if (_reset) return;
        }
        var high = ReceiveInput;
        if (high)
        {
            _lowTicks = 0;
            if (_receiveBreak)
            {
                if (++_markTicks >= Ns16450Constants.HalfBit) _receiveBreak = false;
                return;
            }
        }
        else
        {
            _markTicks = 0;
            if (_lowTicks == 0)
                _lowFrameTicks = Ns16450Constants.Oversampling * (1 + DataBits(_lineControl)
                    + ((_lineControl & Ns16450Constants.ParityEnable) != 0 ? 1 : 0)) + StopTicks(_lineControl);
            if (_lowTicks <= _lowFrameTicks) _lowTicks++;
            if (!_receiveBreak && _lowTicks > _lowFrameTicks)
            {
                _receiveBreak = true;
                _receiveStage = Ns16450Constants.IdleReceive;
                _receiveTicks = 0;
                _lineStatus |= Ns16450Constants.BreakInterrupt;
                ScheduleReceiveInterrupt(Ns16450Constants.BreakInterrupt);
            }
            if (_receiveBreak) return;
        }
        if (_receiveStage == Ns16450Constants.ResynchronizingReceive)
        {
            if (high)
            {
                _receiveStage = Ns16450Constants.IdleReceive;
                _receiveTicks = 0;
                return;
            }
            if (++_receiveTicks < Ns16450Constants.ResynchronizationSamples) return;
            _receiveControl = _lineControl;
            _receiveStage = 0;
            _receiveValue = 0;
            _receiveParityError = false;
            return;
        }
        if (_receiveStage == Ns16450Constants.IdleReceive)
        {
            if (high) { _receiveTicks = 0; return; }
            if (++_receiveTicks < Ns16450Constants.HalfBit) return;
            _receiveControl = _lineControl;
            _receiveStage = 0;
            _receiveTicks = _receiveValue = 0;
            _receiveParityError = false;
            return;
        }
        if (++_receiveTicks < Ns16450Constants.Oversampling) return;
        _receiveTicks = 0;
        var bits = DataBits(_receiveControl);
        if (_receiveStage < bits)
        {
            if (high) _receiveValue |= 1 << _receiveStage;
            _receiveStage++;
            return;
        }
        if ((_receiveControl & Ns16450Constants.ParityEnable) != 0 && _receiveStage == bits)
        {
            _receiveParityError = high != ParityBit(_receiveValue, _receiveControl);
            _receiveStage++;
            return;
        }
        var errors = (_receiveParityError ? Ns16450Constants.ParityError : 0) | (!high ? Ns16450Constants.FramingError : 0)
            | ((_lineStatus & Ns16450Constants.DataReady) != 0 ? Ns16450Constants.OverrunError : 0);
        _received = (byte)_receiveValue;
        _lineStatus |= (byte)(Ns16450Constants.DataReady | errors);
        _receiveStage = high ? Ns16450Constants.IdleReceive : Ns16450Constants.ResynchronizingReceive;
        ScheduleReceiveInterrupt((byte)(Ns16450Constants.DataReady | errors));
    }
}
