using Mc6854Constants = RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Constants.Mc6854Constants;

namespace RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Services;

public sealed partial class Mc6854
{
    private bool _statusDirty = true;
    private byte _cachedStatusOne;
    private byte _cachedStatusTwo;
    private bool _irqOutput;

    private byte StatusOne()
    {
        UpdateStatus();
        return _cachedStatusOne;
    }

    private byte StatusTwo()
    {
        UpdateStatus();
        return _cachedStatusTwo;
    }

    private void UpdateStatus()
    {
        if (_transmitOutputsDirty) PublishTransmitState();
        if (!_statusDirty)
            return;
        _cachedStatusTwo = ComputeStatusTwo();
        _cachedStatusOne = ComputeStatusOne(_cachedStatusTwo);
        _statusDirty = false;
        var asserted = (_cachedStatusOne & Mc6854Constants.Interrupt) != 0;
        if (_irqOutput == asserted) return;
        _irqOutput = asserted;
        IrqChanged?.Invoke(asserted);
    }

    private bool TransmitRoom => _transmitCount <= ((_control2 & Mc6854Constants.TwoByte) != 0 ? 1 : 2);

    private byte RawReceiveStatus()
    {
        var status = _receiveStatus;
        if (!_carrierPresent || _dcdRaised)
            status |= Mc6854Constants.DataCarrierDetect;
        if ((_control1 & Mc6854Constants.ReceiveReset) == 0)
        {
            if (_receiveCount != 0 && _receive[_receiveHead].Address)
                status |= Mc6854Constants.AddressPresent;
            if (_receiveCount >= ((_control2 & Mc6854Constants.TwoByte) != 0 ? 2 : 1))
                status |= Mc6854Constants.ReceiveAvailable;
            if (_rawOnes >= Mc6854Constants.IdleOnes)
                status |= Mc6854Constants.Idle;
            else if (_rawOnes >= Mc6854Constants.AbortOnes)
                status |= Mc6854Constants.AbortReceived;
        }
        return status;
    }

    private byte ComputeStatusTwo()
    {
        var status = RawReceiveStatus();
        if ((_control2 & Mc6854Constants.Prioritize) == 0)
            return status;
        if ((status & Mc6854Constants.ReceiveErrors) != 0)
            return (byte)(status & Mc6854Constants.ReceiveErrors);
        if ((status & Mc6854Constants.Idle) != 0)
            return Mc6854Constants.Idle;
        if ((status & Mc6854Constants.AddressPresent) != 0)
            return Mc6854Constants.AddressPresent;
        return status;
    }

    private byte ComputeStatusOne(byte receive)
    {
        var status = 0;
        if ((receive & Mc6854Constants.ReceiveAvailable) != 0)
            status |= Mc6854Constants.DataAvailable;
        if ((receive & ~Mc6854Constants.ReceiveAvailable) != 0)
            status |= Mc6854Constants.StatusTwoRequest;
        if (_loopOnline && !_loopActive)
            status |= Mc6854Constants.LoopStatus;
        if (_flagDetected && (_control3 & Mc6854Constants.FlagDetectEnable) != 0)
            status |= Mc6854Constants.FlagDetected;
        if (!_clearToSend || _ctsRaised)
            status |= Mc6854Constants.NotClearToSend;
        if (_underrun)
            status |= Mc6854Constants.TransmitUnderrun;
        if ((_control1 & Mc6854Constants.TransmitReset) == 0 &&
            ((_control2 & Mc6854Constants.FrameCompleteMode) != 0 ? _transmitComplete :
                _clearToSend && TransmitRoom && ((_control2 & Mc6854Constants.Prioritize) == 0 || !_underrun)))
            status |= Mc6854Constants.TransmitAvailable;
        // PSE : CTS supprime les deux états Tx inférieurs ; TU supprime TDRA/FC.
        if ((_control2 & Mc6854Constants.Prioritize) != 0)
        {
            if ((status & Mc6854Constants.NotClearToSend) != 0)
                status &= ~(Mc6854Constants.TransmitUnderrun | Mc6854Constants.TransmitAvailable);
            else if ((status & Mc6854Constants.TransmitUnderrun) != 0)
                status &= ~Mc6854Constants.TransmitAvailable;
        }
        var receiveRequest = receive & ~_acknowledgedReceive & ~Mc6854Constants.ReceiveAvailable;
        var rxInterrupt = (_control1 & (Mc6854Constants.ReceiveReset | Mc6854Constants.ReceiveInterrupt)) == Mc6854Constants.ReceiveInterrupt &&
            (receiveRequest != 0 || (status & Mc6854Constants.FlagDetected) != 0 ||
                ((_control1 & Mc6854Constants.ReceiveDma) == 0 && (receive & Mc6854Constants.ReceiveAvailable) != 0));
        var txPending = status & ~_acknowledgedTransmit;
        var txInterrupt = (_control1 & (Mc6854Constants.TransmitReset | Mc6854Constants.TransmitInterrupt)) == Mc6854Constants.TransmitInterrupt &&
            ((txPending & (Mc6854Constants.NotClearToSend | Mc6854Constants.TransmitUnderrun)) != 0 ||
                ((_control1 & Mc6854Constants.TransmitDma) == 0 && (status & Mc6854Constants.TransmitAvailable) != 0));
        if (rxInterrupt || txInterrupt)
            status |= Mc6854Constants.Interrupt;
        return (byte)status;
    }

    private void ClearReceiveStatus()
    {
        _acknowledgedReceive |= (byte)(_readReceiveStatus & (Mc6854Constants.Idle | Mc6854Constants.AbortReceived | Mc6854Constants.DataCarrierDetect));
        _receiveStatus &= (byte)~_readReceiveStatus;
        if ((_readReceiveStatus & Mc6854Constants.DataCarrierDetect) != 0)
            _dcdRaised = false;
        _readReceiveStatus = 0;
        // FD est dans SR1, pas SR2 ; Clear Rx le remet à zéro après lecture SR1.
        if (_flagRead)
            _flagDetected = false;
        _flagRead = false;
    }

    private void ClearTransmitStatus()
    {
        _acknowledgedTransmit |= _readTransmitStatus;
        if ((_readTransmitStatus & Mc6854Constants.TransmitUnderrun) != 0)
            _underrun = false;
        if ((_readTransmitStatus & Mc6854Constants.NotClearToSend) != 0)
            _ctsRaised = false;
        if ((_readTransmitStatus & Mc6854Constants.TransmitAvailable) != 0 && (_control2 & Mc6854Constants.FrameCompleteMode) != 0)
            _transmitComplete = false;
        _readTransmitStatus = 0;
    }

    private void SetReceiveEvent(byte status)
    {
        _statusDirty = true;
        _receiveStatus |= status;
        _acknowledgedReceive &= (byte)~status;
    }
}
