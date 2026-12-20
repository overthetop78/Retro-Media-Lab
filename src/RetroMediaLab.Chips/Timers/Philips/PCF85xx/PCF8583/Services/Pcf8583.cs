using Pcf8583Constants = RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Constants.Pcf8583Constants;
using Pcf8583BusState = RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Enums.Pcf8583BusState;

namespace RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Services;

/// <summary>PCF8583 : mémoire CMOS et calendrier sur les deux lignes I²C du IOC.
/// La carte fournit le temps écoulé ; aucune minuterie, ressource système ou fichier possédé.</summary>
public sealed partial class Pcf8583
{
    private readonly byte[] _memory = new byte[Pcf8583Constants.MemorySize];
    private readonly byte[] _capture = new byte[Pcf8583Constants.ClockCounterCount];
    private readonly int _ticksPerSecond;
    private readonly int _slaveAddress;
    private long _fraction;
    private Pcf8583BusState _state;
    private Pcf8583BusState _afterAcknowledge;
    private bool _scl = true;
    private bool _hostSda = true;
    private bool _pullSdaLow;
    private bool _acknowledged;
    private bool _ackClocked;
    private int _bits;
    private int _shift;
    private int _pointer;

    public Pcf8583(int ticksPerSecond, DateTime? initialTime = null, bool addressPin = false,
        ReadOnlySpan<byte> initialRam = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ticksPerSecond, Pcf8583Constants.HundredthsPerSecond);
        _ticksPerSecond = ticksPerSecond;
        _slaveAddress = Pcf8583Constants.SlaveAddress | (addressPin ? Pcf8583Constants.AddressPinBit : 0);
        if (!initialRam.IsEmpty)
        {
            if (initialRam.Length != Pcf8583Constants.RamSize) throw new ArgumentOutOfRangeException(nameof(initialRam));
            initialRam.CopyTo(_memory.AsSpan(Pcf8583Constants.RamStart));
        }
        SetTime(initialTime ?? DateTime.Now);
    }

    public static int NonvolatileRamStart => Pcf8583Constants.RamStart;
    public static int NonvolatileRamLength => Pcf8583Constants.RamSize;

    public bool Sda => _hostSda && !_pullSdaLow;

    /// <summary>Une remise à zéro de l'ordinateur ne coupe pas la pile du CMOS.</summary>
    public void ResetBus()
    {
        _state = Pcf8583BusState.Idle;
        _scl = _hostSda = true;
        _pullSdaLow = _acknowledged = _ackClocked = false;
        _bits = _shift = 0;
    }

    public byte[] ReadNonvolatileMemory() => (byte[])_memory.Clone();

    public void WriteNonvolatileMemory(ReadOnlySpan<byte> data)
    {
        if (data.Length != Pcf8583Constants.MemorySize) throw new ArgumentOutOfRangeException(nameof(data));
        data.CopyTo(_memory);
        _memory.AsSpan(Pcf8583Constants.Hundredths, Pcf8583Constants.ClockCounterCount).CopyTo(_capture);
        _fraction = 0;
        ResetBus();
    }

    public void WriteLines(bool scl, bool sda)
    {
        var start = _scl && scl && _hostSda && !sda;
        var stop = _scl && scl && !_hostSda && sda;
        var rising = !_scl && scl;
        var falling = _scl && !scl;
        _hostSda = sda;
        _scl = scl;
        if (start)
        {
            _state = Pcf8583BusState.Address;
            _bits = _shift = 0;
            _pullSdaLow = false;
            return;
        }
        if (stop) { _state = Pcf8583BusState.Idle; _pullSdaLow = false; return; }
        if (rising) RisingEdge();
        if (falling) FallingEdge();
    }

    private void RisingEdge()
    {
        switch (_state)
        {
            case Pcf8583BusState.Address:
            case Pcf8583BusState.Pointer:
            case Pcf8583BusState.Write:
                _shift = (_shift << 1) | (_hostSda ? 1 : 0);
                if (++_bits == Pcf8583Constants.BitsPerByte) ReceiveByte((byte)_shift);
                break;
            case Pcf8583BusState.SlaveAcknowledge:
                _ackClocked = true;
                break;
            case Pcf8583BusState.Read:
                _bits++;
                break;
            case Pcf8583BusState.MasterAcknowledge:
                _acknowledged = !_hostSda;
                _ackClocked = true;
                break;
        }
    }

    private void FallingEdge()
    {
        switch (_state)
        {
            case Pcf8583BusState.SlaveAcknowledge:
                if (!_ackClocked) { _pullSdaLow = _acknowledged; break; }
                _pullSdaLow = false;
                _state = _afterAcknowledge;
                _bits = _shift = 0;
                if (_state == Pcf8583BusState.Read) BeginRead();
                break;
            case Pcf8583BusState.Read:
                if (_bits == Pcf8583Constants.BitsPerByte)
                {
                    _pointer = (_pointer + 1) & Pcf8583Constants.AddressMask;
                    _state = Pcf8583BusState.MasterAcknowledge;
                    _ackClocked = false;
                    _pullSdaLow = false;
                }
                else _pullSdaLow = (_shift & (Pcf8583Constants.HighBit >> _bits)) == 0;
                break;
            case Pcf8583BusState.MasterAcknowledge:
                if (!_ackClocked) break;
                _state = _acknowledged ? Pcf8583BusState.Read : Pcf8583BusState.Idle;
                if (_acknowledged) BeginRead();
                break;
        }
    }

    private void ReceiveByte(byte value)
    {
        _acknowledged = true;
        switch (_state)
        {
            case Pcf8583BusState.Address:
                _acknowledged = (value & Pcf8583Constants.SlaveAddressMask) == _slaveAddress;
                _afterAcknowledge = !_acknowledged ? Pcf8583BusState.Idle : (value & Pcf8583Constants.ReadBit) != 0 ? Pcf8583BusState.Read : Pcf8583BusState.Pointer;
                if (_afterAcknowledge == Pcf8583BusState.Read && (_memory[Pcf8583Constants.Control] & Pcf8583Constants.Hold) == 0)
                    _memory.AsSpan(Pcf8583Constants.Hundredths, Pcf8583Constants.ClockCounterCount).CopyTo(_capture);
                break;
            case Pcf8583BusState.Pointer:
                _pointer = value;
                _afterAcknowledge = Pcf8583BusState.Write;
                break;
            case Pcf8583BusState.Write:
                WriteRegister(_pointer, value);
                _pointer = (_pointer + 1) & Pcf8583Constants.AddressMask;
                _afterAcknowledge = Pcf8583BusState.Write;
                break;
        }
        _state = Pcf8583BusState.SlaveAcknowledge;
        _ackClocked = false;
    }

    private void BeginRead()
    {
        _bits = 0;
        _shift = ReadRegister(_pointer);
        _pullSdaLow = (_shift & Pcf8583Constants.HighBit) == 0;
    }

    private byte ReadRegister(int address)
    {
        var value = address is >= Pcf8583Constants.Hundredths and <= Pcf8583Constants.Timer
            ? _capture[address - Pcf8583Constants.Hundredths] : _memory[address];
        if ((_memory[Pcf8583Constants.Control] & Pcf8583Constants.MaskDate) != 0)
        {
            if (address == Pcf8583Constants.Date) value &= Pcf8583Constants.DateMask;
            if (address == Pcf8583Constants.Month) value &= Pcf8583Constants.MonthMask;
        }
        return value;
    }

    private void WriteRegister(int address, byte value)
    {
        if (address == Pcf8583Constants.Control)
        {
            if ((value & Pcf8583Constants.Hold) != 0 && (_memory[Pcf8583Constants.Control] & Pcf8583Constants.Hold) == 0)
                _memory.AsSpan(Pcf8583Constants.Hundredths, Pcf8583Constants.ClockCounterCount).CopyTo(_capture);
            if ((value & Pcf8583Constants.Stop) != 0) _fraction = 0;
        }
        _memory[address] = value;
    }
}
