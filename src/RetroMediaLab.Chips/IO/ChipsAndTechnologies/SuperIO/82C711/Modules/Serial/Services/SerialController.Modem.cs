using SerialConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Constants.SerialControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Services;

internal sealed partial class SerialController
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

    private byte ExternalModemStatus() => (byte)((_cts ? 0 : SerialConstants.StatusCts)
        | (_dsr ? 0 : SerialConstants.StatusDsr) | (_ring ? 0 : SerialConstants.StatusRing) | (_dcd ? 0 : SerialConstants.StatusDcd));

    private void RefreshModem()
    {
        var status = Loopback ? (byte)(((_modemControl & SerialConstants.Rts) != 0 ? SerialConstants.StatusCts : 0)
            | ((_modemControl & SerialConstants.Dtr) != 0 ? SerialConstants.StatusDsr : 0)
            | ((_modemControl & SerialConstants.Out1) != 0 ? SerialConstants.StatusRing : 0)
            | ((_modemControl & SerialConstants.Out2) != 0 ? SerialConstants.StatusDcd : 0)) : ExternalModemStatus();
        var changed = _modemStatus ^ status;
        if (_reset)
        {
            _modemStatus = status;
            return;
        }
        if ((changed & SerialConstants.StatusCts) != 0) _modemDelta |= SerialConstants.DeltaCts;
        if ((changed & SerialConstants.StatusDsr) != 0) _modemDelta |= SerialConstants.DeltaDsr;
        if ((changed & SerialConstants.StatusDcd) != 0) _modemDelta |= SerialConstants.DeltaDcd;
        if ((_modemStatus & SerialConstants.StatusRing) != 0 && (status & SerialConstants.StatusRing) == 0)
            _modemDelta |= SerialConstants.TrailingRing;
        _modemStatus = status;
        UpdateInterrupt();
    }

    private void RefreshOutputs()
    {
        PublishPin(ref _txd, Loopback || (_transmitLine && (_lineControl & SerialConstants.Break) == 0), TransmitChanged);
        PublishPin(ref _dtr, Loopback || (_modemControl & SerialConstants.Dtr) == 0, DtrChanged);
        PublishPin(ref _rts, Loopback || (_modemControl & SerialConstants.Rts) == 0, RtsChanged);
        PublishPin(ref _out1, Loopback || (_modemControl & SerialConstants.Out1) == 0, Out1Changed);
        PublishPin(ref _out2, Loopback || (_modemControl & SerialConstants.Out2) == 0, Out2Changed);
    }

    private static void PublishPin(ref bool pin, bool high, Action<bool>? changed)
    {
        if (pin == high) return;
        pin = high;
        changed?.Invoke(high);
    }
}
