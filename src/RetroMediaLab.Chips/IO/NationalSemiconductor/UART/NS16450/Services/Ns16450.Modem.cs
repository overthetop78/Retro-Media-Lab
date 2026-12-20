using Ns16450Constants = RetroMediaLab.Chips.IO.NationalSemiconductor.UART.NS16450.Constants.Ns16450Constants;

namespace RetroMediaLab.Chips.IO.NationalSemiconductor.UART.NS16450.Services;

public sealed partial class Ns16450
{
    private bool _cts = true;
    private bool _dsr = true;
    private bool _ring = true;
    private bool _dcd = true;
    private bool _txd = true;
    private bool _dtr = true;
    private bool _rts = true;
    private bool _out1 = true;
    private bool _out2 = true;
    private byte _modemStatus;
    private byte _modemDelta;

    public void SetCts(bool high)
    {
        if (_cts == high) return;
        _cts = high;
        RefreshModem();
    }

    public void SetDsr(bool high)
    {
        if (_dsr == high) return;
        _dsr = high;
        RefreshModem();
    }

    public void SetRing(bool high)
    {
        if (_ring == high) return;
        _ring = high;
        RefreshModem();
    }

    public void SetDcd(bool high)
    {
        if (_dcd == high) return;
        _dcd = high;
        RefreshModem();
    }

    private byte ExternalModemStatus() => (byte)((_cts ? 0 : Ns16450Constants.StatusCts)
        | (_dsr ? 0 : Ns16450Constants.StatusDsr) | (_ring ? 0 : Ns16450Constants.StatusRing) | (_dcd ? 0 : Ns16450Constants.StatusDcd));

    private void RefreshModem()
    {
        var status = Loopback ? (byte)(((_modemControl & Ns16450Constants.Rts) != 0 ? Ns16450Constants.StatusCts : 0)
            | ((_modemControl & Ns16450Constants.Dtr) != 0 ? Ns16450Constants.StatusDsr : 0)
            | ((_modemControl & Ns16450Constants.Out1) != 0 ? Ns16450Constants.StatusRing : 0)
            | ((_modemControl & Ns16450Constants.Out2) != 0 ? Ns16450Constants.StatusDcd : 0)) : ExternalModemStatus();
        var changed = _modemStatus ^ status;
        if (_reset)
        {
            _modemStatus = status;
            return;
        }
        if ((changed & Ns16450Constants.StatusCts) != 0) _modemDelta |= Ns16450Constants.DeltaCts;
        if ((changed & Ns16450Constants.StatusDsr) != 0) _modemDelta |= Ns16450Constants.DeltaDsr;
        if ((changed & Ns16450Constants.StatusDcd) != 0) _modemDelta |= Ns16450Constants.DeltaDcd;
        if ((_modemStatus & Ns16450Constants.StatusRing) != 0 && (status & Ns16450Constants.StatusRing) == 0)
            _modemDelta |= Ns16450Constants.TrailingRing;
        _modemStatus = status;
        UpdateInterrupt();
    }

    private void RefreshOutputs()
    {
        PublishPin(ref _txd, Loopback || (_transmitLine && (_lineControl & Ns16450Constants.Break) == 0), TransmitChanged);
        PublishPin(ref _dtr, Loopback || (_modemControl & Ns16450Constants.Dtr) == 0, DtrChanged);
        PublishPin(ref _rts, Loopback || (_modemControl & Ns16450Constants.Rts) == 0, RtsChanged);
        PublishPin(ref _out1, Loopback || (_modemControl & Ns16450Constants.Out1) == 0, Out1Changed);
        PublishPin(ref _out2, Loopback || (_modemControl & Ns16450Constants.Out2) == 0, Out2Changed);
    }

    private static void PublishPin(ref bool pin, bool high, Action<bool>? changed)
    {
        if (pin == high) return;
        pin = high;
        changed?.Invoke(high);
    }
}
