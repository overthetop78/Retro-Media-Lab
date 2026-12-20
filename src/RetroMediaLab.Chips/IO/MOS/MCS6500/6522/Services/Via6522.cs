using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Interfaces;
using Via6522Constants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Constants.Via6522Constants;

namespace RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;

/// <summary>VIA 6522 ; Tick correspond à un cycle de son horloge, indépendamment de la carte propriétaire.</summary>
public sealed partial class Via6522 : IVia6522
{
    public static int PortARegister => Via6522Constants.PortA;

    private readonly byte[] _registers = new byte[Via6522Constants.RegisterCount];
    private int _timer1 = Via6522Constants.CounterMask;
    private int _timer2 = Via6522Constants.CounterMask;
    private int _latch1 = Via6522Constants.CounterMask;
    private bool _timer1Running;
    private bool _timer2Running;
    private bool _timer2Armed;

    public Func<byte>? ReadPortA { get; set; }
    public Func<byte>? ReadPortB { get; set; }
    public Action<byte>? WritePortA { get; set; }
    public Action<byte>? WritePortB { get; set; }
    public Action<byte>? PortAPinsChanged { get; set; }
    public Action<byte>? PortBPinsChanged { get; set; }
    public byte OutputA => _registers[Via6522Constants.PortA];
    public bool Irq => _irq;
    private byte PortBPins => ApplyTimerPb7((byte)(_registers[Via6522Constants.PortB] | ~_registers[Via6522Constants.DirectionB]));

    public void Reset()
    {
        var previousOutputs = ControlOutputs;
        var shift = _registers[Via6522Constants.Shift];
        var latch2Low = _registers[Via6522Constants.Timer2Low];
        Array.Clear(_registers);
        _registers[Via6522Constants.Shift] = shift;
        _registers[Via6522Constants.Timer2Low] = latch2Low;
        InterruptFlags = InterruptEnabled = 0;
        _shiftMode = ViaShiftMode.Disabled;
        _shiftOutput = _shiftUsesTimer = false;
        _controlModeA = _controlModeB = ViaControlMode.FallingInput;
        _timer2Armed = false;
        ResetTimers();
        ResetShift();
        ResetPorts();
        PublishControlOwnership(previousOutputs);
    }

    private void CountTimer2()
    {
        _timer2--;
        if (_timer2 >= 0) return;
        if (_timer2 < 0) _timer2 = Via6522Constants.CounterMask;
        FireTimer2();
    }

    public byte Read(int register)
    {
        register &= Via6522Constants.RegisterMask;
        switch (register)
        {
            case Via6522Constants.PortB:
                var inputB = ReadPinsB();
                AcknowledgePort(false, false);
                return inputB;
            case Via6522Constants.PortA:
                var inputA = ReadPinsA();
                AcknowledgePort(true, true);
                return inputA;
            case Via6522Constants.PortANoHandshake: return ReadPinsA();
            case Via6522Constants.Timer1Low:
                if (!_timer1JustFired) InterruptFlags &= unchecked((byte)~Via6522Constants.Timer1Interrupt);
                return (byte)_timer1;
            case Via6522Constants.Timer1High: return (byte)(_timer1 >> Via6522Constants.HighByteShift);
            case Via6522Constants.Latch1Low: return (byte)_latch1;
            case Via6522Constants.Latch1High: return (byte)(_latch1 >> Via6522Constants.HighByteShift);
            case Via6522Constants.Timer2Low:
                if (!_timer2JustFired) InterruptFlags &= unchecked((byte)~Via6522Constants.Timer2Interrupt);
                return (byte)_timer2;
            case Via6522Constants.Timer2High: return (byte)(_timer2 >> Via6522Constants.HighByteShift);
            case Via6522Constants.Flags: return (byte)(InterruptFlags | (Irq ? Via6522Constants.InterruptSummary : 0));
            case Via6522Constants.Enable: return (byte)(InterruptEnabled | Via6522Constants.InterruptSummary);
            case Via6522Constants.Shift:
                var shifted = _registers[Via6522Constants.Shift];
                StartShift();
                return shifted;
            default: return _registers[register];
        }
    }

    public void Write(int register, byte value)
    {
        register &= Via6522Constants.RegisterMask;
        switch (register)
        {
            case Via6522Constants.PortB:
                _registers[Via6522Constants.PortB] = value;
                WritePortB?.Invoke(value);
                PortBPinsChanged?.Invoke(PortBPins);
                AcknowledgePort(false, true);
                break;
            case Via6522Constants.DirectionB:
                _registers[Via6522Constants.DirectionB] = value;
                PortBPinsChanged?.Invoke(PortBPins);
                break;
            case Via6522Constants.DirectionA:
                _registers[Via6522Constants.DirectionA] = value;
                PortAPinsChanged?.Invoke(PortAPins);
                break;
            case Via6522Constants.PortA:
            case Via6522Constants.PortANoHandshake:
                _registers[Via6522Constants.PortA] = value;
                WritePortA?.Invoke(value);
                PortAPinsChanged?.Invoke(PortAPins);
                if (register == Via6522Constants.PortA) AcknowledgePort(true, true);
                break;
            case Via6522Constants.Timer1Low:
            case Via6522Constants.Latch1Low: _latch1 = (_latch1 & Via6522Constants.HighByteMask) | value; break;
            case Via6522Constants.Timer1High:
                _latch1 = (_latch1 & byte.MaxValue) | value << Via6522Constants.HighByteShift;
                LoadTimer1();
                if (!_timer1JustFired) InterruptFlags &= unchecked((byte)~Via6522Constants.Timer1Interrupt);
                break;
            case Via6522Constants.Latch1High:
                _latch1 = (_latch1 & byte.MaxValue) | value << Via6522Constants.HighByteShift;
                if (!_timer1JustFired) InterruptFlags &= unchecked((byte)~Via6522Constants.Timer1Interrupt);
                break;
            case Via6522Constants.Timer2Low: _registers[Via6522Constants.Timer2Low] = value; break;
            case Via6522Constants.Timer2High:
                _timer2 = _registers[Via6522Constants.Timer2Low] | value << Via6522Constants.HighByteShift;
                _timer2Running = _timer2Armed = true;
                _timer2LoadDelay = Via6522Constants.TimerLoadCycles;
                _timer2Reload = false;
                _lastPb6 = Pb6Level;
                _timer2PulseSampled = false;
                if (!_timer2JustFired) InterruptFlags &= unchecked((byte)~Via6522Constants.Timer2Interrupt);
                break;
            case Via6522Constants.Shift:
                _registers[Via6522Constants.Shift] = value;
                StartShift();
                break;
            case Via6522Constants.Auxiliary:
                var previousShiftOutputs = ControlOutputs;
                var previousMode = _shiftMode;
                _registers[Via6522Constants.Auxiliary] = value;
                _shiftMode = (ViaShiftMode)(value >> Via6522Constants.ShiftModeShift & Via6522Constants.ShiftModeMask);
                _shiftOutput = _shiftMode >= ViaShiftMode.OutputTimer2Continuous;
                _shiftUsesTimer = _shiftMode is ViaShiftMode.InputTimer2 or ViaShiftMode.OutputTimer2Continuous or ViaShiftMode.OutputTimer2;
                _shiftInternalClock = _shiftMode is not (ViaShiftMode.Disabled or ViaShiftMode.InputExternalClock or ViaShiftMode.OutputExternalClock);
                _shiftSystemClock = _shiftMode is ViaShiftMode.InputSystemClock or ViaShiftMode.OutputSystemClock;
                _timer1Continuous = (value & Via6522Constants.Timer1Continuous) != 0;
                _timer1Output = (value & Via6522Constants.Timer1Pb7) != 0;
                _timer2PulseMode = (value & Via6522Constants.Timer2PulseCount) != 0;
                if (_timer1JustFired && (value & Via6522Constants.Timer1Continuous) == 0) _timer1Armed = false;
                ConfigureShift(previousMode);
                PortBPinsChanged?.Invoke(PortBPins);
                PublishControlOwnership(previousShiftOutputs);
                break;
            case Via6522Constants.Peripheral:
                var previousPeripheralOutputs = ControlOutputs;
                var previousA = _controlModeA;
                var previousB = _controlModeB;
                _registers[Via6522Constants.Peripheral] = value;
                _controlModeA = (ViaControlMode)(value >> Via6522Constants.Ca2ModeShift & Via6522Constants.ControlModeMask);
                _controlModeB = (ViaControlMode)(value >> Via6522Constants.Cb2ModeShift & Via6522Constants.ControlModeMask);
                ConfigureControlOutputs(previousA, previousB);
                PublishControlOwnership(previousPeripheralOutputs);
                break;
            case Via6522Constants.Flags: InterruptFlags &= (byte)~(value & Via6522Constants.InterruptMask); break;
            case Via6522Constants.Enable:
                InterruptEnabled = (value & Via6522Constants.InterruptSummary) != 0
                    ? (byte)(InterruptEnabled | (value & Via6522Constants.InterruptMask))
                    : (byte)(InterruptEnabled & ~value);
                break;
            default: _registers[register] = value; break;
        }
    }
}
