using SerialConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Constants.SerialControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Services;

internal sealed partial class SerialController
{
    private bool _rxd = true;
    private int _receiveStage = SerialConstants.IdleReceive;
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
        _receiveInterruptTicks = SerialConstants.ReceiveInterruptDelay;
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
                if (++_markTicks >= SerialConstants.HalfBit) _receiveBreak = false;
                return;
            }
        }
        else
        {
            _markTicks = 0;
            if (_lowTicks == 0)
                _lowFrameTicks = SerialConstants.Oversampling * (1 + DataBits(_lineControl)
                    + ((_lineControl & SerialConstants.ParityEnable) != 0 ? 1 : 0)) + StopTicks(_lineControl);
            if (_lowTicks <= _lowFrameTicks) _lowTicks++;
            if (!_receiveBreak && _lowTicks > _lowFrameTicks)
            {
                _receiveBreak = true;
                _receiveStage = SerialConstants.IdleReceive;
                _receiveTicks = 0;
                _lineStatus |= SerialConstants.BreakInterrupt;
                ScheduleReceiveInterrupt(SerialConstants.BreakInterrupt);
            }
            if (_receiveBreak) return;
        }
        if (_receiveStage == SerialConstants.ResynchronizingReceive)
        {
            if (high)
            {
                _receiveStage = SerialConstants.IdleReceive;
                _receiveTicks = 0;
                return;
            }
            if (++_receiveTicks < SerialConstants.ResynchronizationSamples) return;
            _receiveControl = _lineControl;
            _receiveStage = 0;
            _receiveValue = 0;
            _receiveParityError = false;
            return;
        }
        if (_receiveStage == SerialConstants.IdleReceive)
        {
            if (high) { _receiveTicks = 0; return; }
            if (++_receiveTicks < SerialConstants.HalfBit) return;
            _receiveControl = _lineControl;
            _receiveStage = 0;
            _receiveTicks = _receiveValue = 0;
            _receiveParityError = false;
            return;
        }
        if (++_receiveTicks < SerialConstants.Oversampling) return;
        _receiveTicks = 0;
        var bits = DataBits(_receiveControl);
        if (_receiveStage < bits)
        {
            if (high) _receiveValue |= 1 << _receiveStage;
            _receiveStage++;
            return;
        }
        if ((_receiveControl & SerialConstants.ParityEnable) != 0 && _receiveStage == bits)
        {
            _receiveParityError = high != ParityBit(_receiveValue, _receiveControl);
            _receiveStage++;
            return;
        }
        var errors = (_receiveParityError ? SerialConstants.ParityError : 0) | (!high ? SerialConstants.FramingError : 0)
            | ((_lineStatus & SerialConstants.DataReady) != 0 ? SerialConstants.OverrunError : 0);
        _received = (byte)_receiveValue;
        _lineStatus |= (byte)(SerialConstants.DataReady | errors);
        _receiveStage = high ? SerialConstants.IdleReceive : SerialConstants.ResynchronizingReceive;
        ScheduleReceiveInterrupt((byte)(SerialConstants.DataReady | errors));
    }
}
