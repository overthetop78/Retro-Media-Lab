using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Enums;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Interfaces;
using Acia6850Constants = RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Constants.Acia6850Constants;

namespace RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;

/// <summary>MC6850 : registres de bus, signaux modem et deux chemins serie a horloges independantes.</summary>
/// <remarks>La modulation, les supports et les fichiers appartiennent a la carte. Read/Write correspondent
/// a un acces de bus deja valide par CS/E. Les broches serie se cadencent explicitement, ou par Tick pour TxC.</remarks>
public sealed partial class Acia6850 : IAcia6850
{
    private readonly int _ticksPerSecond;
    private readonly int _serialClock;
    private byte _control;
    private byte _data;
    private byte _status;
    private bool _masterReset;
    private bool _firstMasterReset;
    private bool _dcdInput;
    private bool _dcdObserved;
    private bool _dcdPending;
    private bool _dcdStatusRead;
    private bool _ctsBlocked;
    private bool _overrunPending;
    private bool _receiveIrqEnabled;
    private bool _transmitIrqEnabled;
    private bool _break;
    private bool _irq;
    private int _divider;
    private int _dataBits;
    private bool _hasParity;
    private bool _oddParity;
    private int _stopBits;
    private int _baudRateOverride;
    private int _baudRate;
    private long _inputClockRate;
    private long _clockPhase;

    public Acia6850(int ticksPerSecond, int serialClock)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        ArgumentOutOfRangeException.ThrowIfNegative(serialClock);
        _ticksPerSecond = ticksPerSecond;
        _serialClock = serialClock;
        Reset();
    }

    /// <summary>Niveau physique de TXD : true au repos (mark), false pour start/space/break.</summary>
    public bool TransmitBit => _masterReset || (!_break && _transmitLine);
    /// <summary>Niveau physique de RTS : false est la demande active basse.</summary>
    public bool RtsHigh { get; private set; }
    public bool Irq => _irq;
    public Action<bool>? IrqChanged { get; set; }
    public int BaudRate => _baudRate;
    public int ClockDivider => _masterReset ? 0 : _divider;
    public Acia6850WordFormat WordFormat { get; private set; }
    public Acia6850TransmitControl TransmitControl { get; private set; }

    /// <summary>Adaptation de l'horloge par la carte ; zero suit le diviseur programme.</summary>
    public int BaudRateOverride
    {
        get => _baudRateOverride;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _baudRateOverride = value;
            UpdateClockRate();
        }
    }

    /// <summary>Initialisation du modele, et non une broche RESET inexistante sur le boitier.</summary>
    /// <remarks>Les entrees CTS/DCD restent des conditions externes. Le logiciel doit programmer le controle.</remarks>
    public void Reset()
    {
        var previousData = TransmitBit;
        var previousRequest = RtsHigh;
        var previousDivider = ClockDivider;
        _data = 0;
        _clockPhase = 0;
        _firstMasterReset = true;
        _control = Acia6850Constants.MasterResetSelection;
        DecodeControl();
        ClearTransfers();
        RtsHigh = true;
        NotifyControlChanges(previousData, previousRequest, previousDivider);
    }

    public byte Read(bool data)
    {
        if (!data)
        {
            _dcdStatusRead = _dcdPending;
            var status = _status;
            if (_ctsBlocked) status |= Acia6850Constants.ClearToSendBlocked;
            if (_dcdObserved || _dcdPending) status |= Acia6850Constants.CarrierAbsent;
            if (_masterReset || _ctsBlocked) status &= unchecked((byte)~Acia6850Constants.TransmitDataEmpty);
            if (_masterReset || _dcdObserved) status &= unchecked((byte)~Acia6850Constants.ReceiveDataFull);
            if (_irq) status |= Acia6850Constants.InterruptRequest;
            return status;
        }

        // The unread byte survives an overrun; only this read exposes the pending loss.
        if (_overrunPending)
        {
            _status |= Acia6850Constants.Overrun | Acia6850Constants.ReceiveDataFull;
            _overrunPending = false;
        }
        else
            _status &= unchecked((byte)~(Acia6850Constants.Overrun | Acia6850Constants.ReceiveDataFull));
        if (_dcdStatusRead)
        {
            _dcdPending = false;
            _dcdStatusRead = false;
        }
        UpdateIrq();
        return _data;
    }

    public void Write(bool data, byte value)
    {
        if (data)
        {
            if (_masterReset) return;
            _transmitData = value;
            _transmitPending = true;
            _status &= unchecked((byte)~Acia6850Constants.TransmitDataEmpty);
        }
        else
        {
            var previousData = TransmitBit;
            var previousRequest = RtsHigh;
            var previousDivider = ClockDivider;
            _control = value;
            DecodeControl();
            if (_masterReset)
            {
                ClearTransfers();
                if (_firstMasterReset) RtsHigh = true;
                _firstMasterReset = false;
            }
            UpdateIrq();
            NotifyControlChanges(previousData, previousRequest, previousDivider);
            return;
        }
        UpdateIrq();
    }

    public void SetCts(bool blocked)
    {
        _ctsBlocked = blocked;
        UpdateIrq();
    }

    /// <summary>DCD est echantillonne par RxC ; changer cette entree ne cree pas une horloge.</summary>
    public void SetDcd(bool high) => _dcdInput = high;

    private void DecodeControl()
    {
        _divider = (_control & Acia6850Constants.DividerMask) switch
        {
            0 => Acia6850Constants.DirectClockDivider,
            1 => Acia6850Constants.ClockDivider16,
            2 => Acia6850Constants.ClockDivider64,
            _ => Acia6850Constants.ResetClockDivider
        };
        _masterReset = _divider == Acia6850Constants.ResetClockDivider;
        WordFormat = (Acia6850WordFormat)((_control >> Acia6850Constants.WordFormatShift) & Acia6850Constants.WordFormatMask);
        _dataBits = (int)WordFormat < Acia6850Constants.FirstEightBitFormat ? Acia6850Constants.SevenDataBits : Acia6850Constants.EightDataBits;
        _hasParity = WordFormat is not (Acia6850WordFormat.EightNoParityOneStop or Acia6850WordFormat.EightNoParityTwoStops);
        _oddParity = ((int)WordFormat & Acia6850Constants.LeastSignificantBit) != 0;
        _stopBits = WordFormat is Acia6850WordFormat.SevenEvenTwoStops or Acia6850WordFormat.SevenOddTwoStops
            or Acia6850WordFormat.EightNoParityTwoStops ? Acia6850Constants.TwoStopBits : Acia6850Constants.OneStopBit;
        TransmitControl = (Acia6850TransmitControl)((_control >> Acia6850Constants.TransmitControlShift) & Acia6850Constants.TransmitControlMask);
        _break = TransmitControl == Acia6850TransmitControl.SendBreak;
        RtsHigh = TransmitControl == Acia6850TransmitControl.ReleaseRequestToSend;
        _transmitIrqEnabled = TransmitControl == Acia6850TransmitControl.RequestToSendWithInterrupt;
        _receiveIrqEnabled = (_control & Acia6850Constants.ReceiveInterruptEnable) != 0;
        UpdateClockRate();
    }

    private void UpdateClockRate()
    {
        _baudRate = _masterReset ? 0 : _baudRateOverride > Acia6850Constants.FollowProgrammedBaudRate
            ? _baudRateOverride : _serialClock / _divider;
        _inputClockRate = _baudRateOverride > Acia6850Constants.FollowProgrammedBaudRate && !_masterReset
            ? (long)_baudRateOverride * _divider : _serialClock;
    }

    private void ClearTransfers()
    {
        _status = Acia6850Constants.TransmitDataEmpty;
        _dcdObserved = _dcdInput;
        _dcdPending = false;
        _dcdStatusRead = false;
        _overrunPending = false;
        CancelReceive();
        _receiveClockCounter = 0;
        _receiveWaitMark = false;
        _transmitState = Acia6850TransmitState.Idle;
        _transmitPending = false;
        _transmitClockCounter = 0;
        _transmitLine = true;
        SetIrq(false);
    }

    private void UpdateIrq() => SetIrq(!_masterReset
        && ((_receiveIrqEnabled && ((_status & Acia6850Constants.ReceiveDataFull) != 0 || _overrunPending || _dcdPending))
            || (_transmitIrqEnabled && (_status & Acia6850Constants.TransmitDataEmpty) != 0 && !_ctsBlocked)));

    private void SetIrq(bool asserted)
    {
        if (_irq == asserted) return;
        _irq = asserted;
        IrqChanged?.Invoke(asserted);
    }
}
