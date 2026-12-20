using Mos6551Constants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Constants.Mos6551Constants;

namespace RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Services;

public sealed partial class Mos6551
{
    private int _receiveStep = Mos6551Constants.IdleReceive;
    private int _receiveTicks;
    private int _receiveValue;
    private bool _receiveParity;
    private bool _receiveParityError;
    private bool _receiveWaitMark;
    private uint _echoHistory;
    private bool _echoDelayedRxd = true;
    private bool _echoAwaitStart;

    private void ReceiveClock()
    {
        if (_echo)
        {
            _echoDelayedRxd = (_echoHistory & (Mos6551Constants.LeastSignificantBit << (Mos6551Constants.HalfBit - Mos6551Constants.LeastSignificantBit))) != 0;
            _echoHistory = (_echoHistory << Mos6551Constants.LeastSignificantBit) | (_rxd ? Mos6551Constants.LeastSignificantBit : 0u);
        }
        if (_dcd) { _receiveStep = Mos6551Constants.IdleReceive; _receiveTicks = 0; return; }
        if (_receiveStep == Mos6551Constants.IdleReceive)
        {
            if (!_enabled) return;
            if (_receiveWaitMark)
            {
                if (_rxd) _receiveWaitMark = false;
                return;
            }
            if (_receiveTicks == 0 && _rxd) return;
            if (++_receiveTicks < Mos6551Constants.HalfBit) return;
            _receiveTicks = 0;
            if (_rxd) return; // Le niveau à mi-start qualifie le start, pas tous les échantillons intermédiaires.
            _receiveStep = 0;
            _receiveValue = 0;
            _receiveParity = _receiveParityError = false;
            if (!_cts && (_status & Mos6551Constants.Overrun) == 0) _echoAwaitStart = false;
            return;
        }
        var payload = _dataBits + (_parity != 0 ? Mos6551Constants.LeastSignificantBit : 0);
        var stopSample = _stopTicks == Mos6551Constants.OneAndHalfStopTicks
            ? Mos6551Constants.OneAndHalfStopSample : _stopTicks + Mos6551Constants.ReceiveStopSampleOffset;
        if (++_receiveTicks < (_receiveStep < payload ? Mos6551Constants.Oversampling : stopSample)) return;
        _receiveTicks = 0;
        if (_receiveStep < _dataBits)
        {
            if (_rxd) _receiveValue |= Mos6551Constants.LeastSignificantBit << _receiveStep;
            _receiveParity ^= _rxd;
            ++_receiveStep;
            return;
        }
        if (_receiveStep < payload)
        {
            _receiveParity ^= _rxd;
            _receiveParityError = _parity == Mos6551Constants.OddParity ? !_receiveParity
                : _parity == Mos6551Constants.EvenParity && _receiveParity;
            ++_receiveStep;
            return;
        }
        var errors = (_receiveParityError ? Mos6551Constants.ParityError : 0) | (!_rxd ? Mos6551Constants.FramingError : 0);
        if ((_status & Mos6551Constants.ReceiveFull) != 0)
        {
            errors |= Mos6551Constants.Overrun;
            _echoAwaitStart = true;
        }
        else
            _receiveData = (byte)_receiveValue;
        _status = (byte)((_status & ~(Mos6551Constants.ParityError | Mos6551Constants.FramingError)) | Mos6551Constants.ReceiveFull | errors);
        if (_receiveInterrupt) RaiseInterrupt(Mos6551Constants.ReceiveFull);
        _receiveWaitMark = !_rxd && _receiveValue == 0;
        _receiveStep = Mos6551Constants.IdleReceive;
    }
}
