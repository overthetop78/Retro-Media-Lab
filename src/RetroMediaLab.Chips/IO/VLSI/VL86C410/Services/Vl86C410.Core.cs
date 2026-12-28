using RetroMediaLab.Chips.IO.VLSI.VL86C410.Enums;
using Vl86C410Constants = RetroMediaLab.Chips.IO.VLSI.VL86C410.Constants.Vl86C410Constants;

namespace RetroMediaLab.Chips.IO.VLSI.VL86C410.Services;

/// <summary>IOC : interruptions, quatre compteurs 2 MHz, port ouvert et KART 8N2.</summary>
public sealed partial class Vl86C410
{
    public Vl86C410() { }

    private readonly ushort[] _timerReload = new ushort[Vl86C410Constants.TimerCount];
    private readonly int[] _timerRemaining = new int[Vl86C410Constants.TimerCount];
    private readonly ushort[] _timerLatched = new ushort[Vl86C410Constants.TimerCount];
    private byte _control;
    private byte _controlInputs;
    private byte _irqA;
    private byte _irqB;
    private byte _fiq;
    private byte _maskA;
    private byte _maskB;
    private byte _maskFiq;
    private bool _fallingPin;
    private bool _risingPin;
    private byte _receiveData;
    private byte _receiveShift;
    private int _receiveRemaining;
    private bool _receiveSignalled;
    private byte _transmitData;
    private int _transmitRemaining;

    public bool Irq => ((StatusA & _maskA) | (_irqB & _maskB)) != 0;
    public bool Fiq => (StatusFiq & _maskFiq) != 0;
    public byte StatusA => (byte)(_irqA | Vl86C410Constants.ForceInterrupt);
    public byte StatusB => _irqB;
    public byte StatusFiq => (byte)(_fiq | Vl86C410Constants.ForceInterrupt | (~(_control & _controlInputs) & Vl86C410Constants.ControlFiqPins));
    public bool KeyboardReceiveBusy => _receiveRemaining != 0;
    public byte ControlOutput => _control;
    public Action<byte>? ControlWritten { get; set; }
    public Action<byte>? KeyboardTransmitted { get; set; }
    public Action<int>? BaudTransitions { get; set; }

    public void Reset(bool cold)
    {
        _control = Vl86C410Constants.InitialControl;
        _controlInputs = Vl86C410Constants.ControlPins;
        _fallingPin = true;
        _risingPin = false;
        _irqA = cold ? Vl86C410Constants.PowerOnInterrupt : (byte)0;
        _irqB = Vl86C410Constants.KeyboardTransmitInterrupt;
        _fiq = _maskA = _maskB = _maskFiq = 0;
        _receiveData = _receiveShift = _transmitData = 0;
        _receiveRemaining = _transmitRemaining = 0;
        _receiveSignalled = false;
        Array.Clear(_timerReload);
        Array.Clear(_timerLatched);
        Array.Fill(_timerRemaining, 1);
    }

    public void SetControlInputs(byte pins) => _controlInputs = (byte)(pins & Vl86C410Constants.ControlPins);

    public void SetFallingInput(bool high)
    {
        if (_fallingPin && !high) _irqA |= Vl86C410Constants.FallingInterrupt;
        _fallingPin = high;
    }

    public void SetFlyback(bool high)
    {
        if (!_risingPin && high) _irqA |= Vl86C410Constants.FlybackInterrupt;
        _risingPin = high;
    }

    public void SetIrqA(byte mask, bool active) => _irqA = active ? (byte)(_irqA | mask) : (byte)(_irqA & ~mask);
    public void SetIrqB(byte mask, bool active) => _irqB = active ? (byte)(_irqB | mask) : (byte)(_irqB & ~mask);
    public void SetFiq(byte mask, bool active) => _fiq = active ? (byte)(_fiq | mask) : (byte)(_fiq & ~mask);

    public byte Read(uint address)
    {
        var register = (Vl86C410Register)(address & Vl86C410Constants.RegisterMask);
        if (register >= Vl86C410Register.TimerBase)
        {
            var offset = (int)(register - Vl86C410Register.TimerBase);
            var timer = offset / Vl86C410Constants.TimerStride;
            return (offset & Vl86C410Constants.TimerRegisterMask) switch
            {
                Vl86C410Constants.TimerLow => (byte)_timerLatched[timer],
                Vl86C410Constants.TimerHigh => (byte)(_timerLatched[timer] >> Vl86C410Constants.ByteBits),
                _ => 0
            };
        }
        switch (register)
        {
            case Vl86C410Register.Control:
                return (byte)((_control & _controlInputs & Vl86C410Constants.ControlPins) |
                    (_fallingPin ? Vl86C410Constants.ControlFallingPin : 0) | (_risingPin ? Vl86C410Constants.ControlRisingPin : 0));
            case Vl86C410Register.Keyboard:
                _irqB &= unchecked((byte)~Vl86C410Constants.KeyboardReceiveInterrupt);
                return _receiveData;
            case Vl86C410Register.IrqStatusA: return StatusA;
            case Vl86C410Register.IrqRequestA: return (byte)(StatusA & _maskA);
            case Vl86C410Register.IrqMaskA: return _maskA;
            case Vl86C410Register.IrqStatusB: return StatusB;
            case Vl86C410Register.IrqRequestB: return (byte)(_irqB & _maskB);
            case Vl86C410Register.IrqMaskB: return _maskB;
            case Vl86C410Register.FiqStatus: return StatusFiq;
            case Vl86C410Register.FiqRequest: return (byte)(StatusFiq & _maskFiq);
            case Vl86C410Register.FiqMask: return _maskFiq;
            default: return 0;
        }
    }

    public void Write(uint address, byte value)
    {
        var register = (Vl86C410Register)(address & Vl86C410Constants.RegisterMask);
        if (register >= Vl86C410Register.TimerBase)
        {
            var offset = (int)(register - Vl86C410Register.TimerBase);
            var timer = offset / Vl86C410Constants.TimerStride;
            switch (offset & Vl86C410Constants.TimerRegisterMask)
            {
                case Vl86C410Constants.TimerLow: _timerReload[timer] = (ushort)((_timerReload[timer] & Vl86C410Constants.HighByteMask) | value); break;
                case Vl86C410Constants.TimerHigh: _timerReload[timer] = (ushort)((_timerReload[timer] & Vl86C410Constants.LowByteMask) | (value << Vl86C410Constants.ByteBits)); break;
                case Vl86C410Constants.TimerGo: _timerRemaining[timer] = _timerReload[timer] + 1; break;
                case Vl86C410Constants.TimerLatch: _timerLatched[timer] = (ushort)(_timerRemaining[timer] - 1); break;
            }
            return;
        }
        switch (register)
        {
            case Vl86C410Register.Control:
                _control = value;
                ControlWritten?.Invoke(value);
                break;
            case Vl86C410Register.Keyboard:
                _transmitData = value;
                _transmitRemaining = SerialHalfBitTicks * Vl86C410Constants.SerialFrameHalfBits;
                _irqB &= unchecked((byte)~Vl86C410Constants.KeyboardTransmitInterrupt);
                break;
            case Vl86C410Register.IrqRequestA: _irqA &= (byte)~(value & Vl86C410Constants.IrqLatchedMask); break;
            case Vl86C410Register.IrqMaskA: _maskA = value; break;
            case Vl86C410Register.IrqMaskB: _maskB = value; break;
            case Vl86C410Register.FiqMask: _maskFiq = value; break;
        }
    }

    private int SerialHalfBitTicks => (_timerReload[Vl86C410Constants.KeyboardTimer] + 1) * Vl86C410Constants.SerialTicksPerHalfBit;

    public bool ReceiveKeyboardByte(byte value)
    {
        if (KeyboardReceiveBusy) return false;
        _receiveShift = value;
        _receiveRemaining = SerialHalfBitTicks * Vl86C410Constants.SerialFrameHalfBits;
        _receiveSignalled = false;
        return true;
    }

    /// <summary>Avance l'IOC en ticks 2 MHz, indépendamment de la fréquence du CPU.</summary>
    public void Advance(int ticks)
    {
        if (ticks <= 0) return;
        for (var timer = 0; timer < Vl86C410Constants.TimerCount; timer++)
        {
            var remaining = _timerRemaining[timer] - ticks;
            if (remaining > 0) { _timerRemaining[timer] = remaining; continue; }
            var period = _timerReload[timer] + 1;
            int transitions;
            if (remaining == 0)
            {
                transitions = 1;
                _timerRemaining[timer] = period;
            }
            else
            {
                transitions = 1 + (-remaining / period);
                _timerRemaining[timer] = period - (-remaining % period);
            }
            if (timer < Vl86C410Constants.InterruptTimerCount) _irqA |= (byte)(Vl86C410Constants.TimerZeroInterrupt << timer);
            else if (timer == Vl86C410Constants.BaudTimer) BaudTransitions?.Invoke(transitions);
        }
        if (_receiveRemaining > 0)
        {
            _receiveRemaining = Math.Max(0, _receiveRemaining - ticks);
            if (!_receiveSignalled && _receiveRemaining <= SerialHalfBitTicks * (Vl86C410Constants.SerialFrameHalfBits - Vl86C410Constants.ReceiveInterruptHalfBits))
            {
                _receiveData = _receiveShift;
                _receiveSignalled = true;
                _irqB |= Vl86C410Constants.KeyboardReceiveInterrupt;
            }
        }
        if (_transmitRemaining > 0)
        {
            _transmitRemaining = Math.Max(0, _transmitRemaining - ticks);
            if (_transmitRemaining == 0)
            {
                _irqB |= Vl86C410Constants.KeyboardTransmitInterrupt;
                KeyboardTransmitted?.Invoke(_transmitData);
            }
        }
    }
}
