using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Interfaces;
using SerialConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Constants.SerialControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Services;

/// <summary>NS16450 registers and electrical pins, without a FIFO or host serial transport.</summary>
/// <remarks>National Semiconductor datasheet, sections 7–8. Modem inputs and outputs use
/// physical pin levels; the status register exposes the complemented input signals.</remarks>
internal sealed partial class SerialController : ISerialController
{
    private readonly int _ticksPerSecond;
    private readonly int _sourceClock;
    private readonly int _clockDivider;
    private readonly bool _externalReceiveClock;
    private ushort _divisor;
    private byte _interruptEnable;
    private byte _lineControl;
    private byte _modemControl;
    private byte _lineStatus;
    private byte _scratch;
    private byte _received;
    private byte _holding;
    private bool _holdingFull;
    private bool _transmitInterrupt;
    private bool _irq;
    private long _clockPhase;
    private long _clockPeriod;
    private bool _reset;

    public SerialController(int ticksPerSecond, int sourceClockHz = SerialConstants.DefaultClockHz,
        int clockDivider = 1, bool externalReceiveClock = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceClockHz);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clockDivider);
        if ((long)ticksPerSecond * clockDivider > long.MaxValue / ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(clockDivider));
        _ticksPerSecond = ticksPerSecond;
        _sourceClock = sourceClockHz;
        _clockDivider = clockDivider;
        _externalReceiveClock = externalReceiveClock;
        Reset();
    }

    public Action<bool>? InterruptChanged { get; set; }
    public Action<bool>? TransmitChanged { get; set; }
    public Action<bool>? DtrChanged { get; set; }
    public Action<bool>? RtsChanged { get; set; }
    public Action<bool>? Out1Changed { get; set; }
    public Action<bool>? Out2Changed { get; set; }
    public bool Irq => _irq;
    public bool Txd => _txd;
    public bool Dtr => _dtr;
    public bool Rts => _rts;
    public bool Out1 => _out1;
    public bool Out2 => _out2;
    private bool Loopback => (_modemControl & SerialConstants.Loopback) != 0;
    private bool DivisorAccess => (_lineControl & SerialConstants.DivisorAccess) != 0;

    public void SetReset(bool active)
    {
        if (_reset == active) return;
        _reset = active;
        if (active) Reset();
    }

    public void Reset()
    {
        // DLL/DLM and SCR have no specified master-reset value in the reset-function table.
        _interruptEnable = _lineControl = _modemControl = 0;
        _lineStatus = SerialConstants.InitialLineStatus;
        _holdingFull = _transmitInterrupt = false;
        ResetSerial();
        _busWriteActive = _busReadActive = false;
        _modemStatus = ExternalModemStatus();
        _modemDelta = 0;
        RefreshOutputs();
        UpdateInterrupt();
    }

    public byte Read(int register)
    {
        switch ((SerialControllerRegister)(register & SerialConstants.RegisterMask))
        {
            case SerialControllerRegister.DataDivisorLow:
                if (DivisorAccess) return (byte)_divisor;
                var received = _received;
                _lineStatus &= unchecked((byte)~SerialConstants.DataReady);
                ClearReceiveInterrupt(SerialConstants.DataReady);
                UpdateInterrupt();
                return received;
            case SerialControllerRegister.InterruptEnableDivisorHigh:
                return DivisorAccess ? (byte)(_divisor >> SerialConstants.ByteBits) : _interruptEnable;
            case SerialControllerRegister.InterruptId:
                var interrupt = PendingInterrupt();
                if (interrupt == SerialControllerInterrupt.TransmitEmpty)
                {
                    _transmitInterrupt = false;
                    UpdateInterrupt();
                }
                return (byte)interrupt;
            case SerialControllerRegister.LineControl: return _lineControl;
            case SerialControllerRegister.ModemControl: return _modemControl;
            case SerialControllerRegister.LineStatus:
                var status = _lineStatus;
                _lineStatus &= unchecked((byte)~SerialConstants.ReceiveErrors);
                ClearReceiveInterrupt(SerialConstants.ReceiveErrors);
                UpdateInterrupt();
                return status;
            case SerialControllerRegister.ModemStatus:
                var modem = (byte)(_modemStatus | _modemDelta);
                _modemDelta = 0;
                UpdateInterrupt();
                return modem;
            default: return _scratch;
        }
    }

    public void Write(int register, byte value)
    {
        if (_reset) return;
        switch ((SerialControllerRegister)(register & SerialConstants.RegisterMask))
        {
            case SerialControllerRegister.DataDivisorLow:
                if (DivisorAccess)
                {
                    var previousBaudOut = BaudOutHigh;
                    _divisor = (ushort)((_divisor & ~SerialConstants.ByteMask) | value);
                    ReloadClockPeriod(previousBaudOut);
                }
                else
                {
                    WriteHolding(value);
                }
                break;
            case SerialControllerRegister.InterruptEnableDivisorHigh:
                if (DivisorAccess)
                {
                    var previousBaudOut = BaudOutHigh;
                    _divisor = (ushort)((_divisor & SerialConstants.ByteMask) | value << SerialConstants.ByteBits);
                    ReloadClockPeriod(previousBaudOut);
                }
                else
                {
                    if ((value & SerialConstants.EnableTransmitEmpty) != 0 && (_interruptEnable & SerialConstants.EnableTransmitEmpty) == 0
                        && (_lineStatus & SerialConstants.HoldingEmpty) != 0) _transmitInterrupt = true;
                    _interruptEnable = (byte)(value & SerialConstants.InterruptEnableMask);
                }
                break;
            case SerialControllerRegister.LineControl:
                _lineControl = value;
                RefreshOutputs();
                break;
            case SerialControllerRegister.ModemControl:
                _modemControl = (byte)(value & SerialConstants.ModemControlMask);
                RefreshOutputs();
                RefreshModem();
                break;
            case SerialControllerRegister.Scratch:
                _scratch = value;
                break;
            // IIR, LSR and MSR are not writable software registers. In particular there is no FCR.
        }
        UpdateInterrupt();
    }

    private SerialControllerInterrupt PendingInterrupt()
    {
        if ((_interruptEnable & SerialConstants.EnableLineStatus) != 0 && (_receiveInterruptStatus & SerialConstants.ReceiveErrors) != 0)
            return SerialControllerInterrupt.LineStatus;
        if ((_interruptEnable & SerialConstants.EnableReceivedData) != 0 && (_receiveInterruptStatus & SerialConstants.DataReady) != 0)
            return SerialControllerInterrupt.ReceivedData;
        if ((_interruptEnable & SerialConstants.EnableTransmitEmpty) != 0 && _transmitInterrupt)
            return SerialControllerInterrupt.TransmitEmpty;
        if ((_interruptEnable & SerialConstants.EnableModemStatus) != 0 && _modemDelta != 0)
            return SerialControllerInterrupt.ModemStatus;
        return SerialControllerInterrupt.None;
    }

    private void UpdateInterrupt()
    {
        var irq = PendingInterrupt() != SerialControllerInterrupt.None;
        if (_irq == irq) return;
        _irq = irq;
        InterruptChanged?.Invoke(irq);
    }
}
