using Hd146818Constants = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Interfaces;

namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;

/// <summary>Registres, diviseurs et calendrier Hitachi. Aucune horloge de l'hôte dans le circuit.</summary>
public sealed partial class Hd146818 : IHd146818
{
    private readonly byte[] _registers = new byte[Hd146818Constants.RegisterCount];
    private bool _reset;
    private bool _powerSense;
    private bool _irq;
    private bool _squareWave;
    private bool _clockOut;
    private bool _clockFrequencySelect;
    private Action<bool>? _squareWaveChanged;
    private Action<bool>? _clockOutChanged;
    private bool _updateInProgress;
    private long _nextUip;
    private long _updateEnd = long.MaxValue;

    public Hd146818(long referenceFrequency = Hd146818Constants.LowFrequency, int oscillatorFrequency = Hd146818Constants.LowFrequency,
        Hd146818Variant variant = Hd146818Variant.Hd146818)
    {
        if (referenceFrequency <= 0) throw new ArgumentOutOfRangeException(nameof(referenceFrequency));
        if (oscillatorFrequency <= 0 || oscillatorFrequency > int.MaxValue / Hd146818Constants.HalfClocksPerCycle)
            throw new ArgumentOutOfRangeException(nameof(oscillatorFrequency));
        if (!Enum.IsDefined(variant)) throw new ArgumentOutOfRangeException(nameof(variant));
        ReferenceFrequency = referenceFrequency;
        ClockFrequency = oscillatorFrequency;
        Variant = variant;
        RestartUpdatePhase();
    }

    public long ReferenceFrequency { get; }
    public int ClockFrequency { get; }
    public Hd146818Variant Variant { get; }
    public bool Irq => _irq;
    public bool SquareWave => _squareWave;
    public bool ClockOut => _clockOut;
    public bool OscillatorHigh => (_halfClocks & 1) != 0;
    public bool CalendarDataAvailable => _updateEnd == long.MaxValue || _halfClocks < _updateEnd - UpdateHalfClocks;
    public Action<bool>? IrqChanged { get; set; }
    public Action<bool>? SquareWaveChanged
    {
        get => _squareWaveChanged;
        set { _squareWaveChanged = value; PublishNextClockEvent(); }
    }
    public Action<bool>? ClockOutChanged
    {
        get => _clockOutChanged;
        set { _clockOutChanged = value; PublishNextClockEvent(); }
    }
    public Action<long?>? NextClockEventChanged { get; set; }
    private int Divider => (_registers[Hd146818Constants.StatusA] & Hd146818Constants.DividerMask) >> Hd146818Constants.DividerShift;
    private bool Running => Divider <= Hd146818Constants.LowFrequencyDivider;
    private bool UpdatesEnabled => Running && (_registers[Hd146818Constants.StatusB] & Hd146818Constants.StopUpdates) == 0;
    private int DividerPeriod => Divider switch { 0 => Hd146818Constants.HighFrequency, 1 => Hd146818Constants.MediumFrequency, _ => Hd146818Constants.LowFrequency };
    private int WarningHalfClocks => DividerPeriod * Hd146818Constants.HalfClocksPerCycle / Hd146818Constants.WarningDivisor;
    private int UpdateHalfClocks => Hd146818Constants.HalfClocksPerCycle * (Divider switch
    {
        0 => Hd146818Constants.HighUpdateCycles,
        1 => Hd146818Constants.MediumUpdateCycles,
        _ => Hd146818Constants.LowUpdateCycles
    });
    private long PeriodicHalfPeriod
    {
        get
        {
            var rate = _registers[Hd146818Constants.StatusA] & Hd146818Constants.LowNibble;
            if (rate == 0 || !Running) return 0;
            if (Divider == Hd146818Constants.LowFrequencyDivider && rate <= 2) rate += 7;
            return (long)DividerPeriod * Hd146818Constants.HalfClocksPerCycle * (1L << (rate - 1)) / Hd146818Constants.LowFrequency;
        }
    }

    public byte ReadRegister(int address)
    {
        address &= Hd146818Constants.AddressMask;
        switch (address)
        {
            case Hd146818Constants.StatusA:
                return (byte)(_registers[address] | (_updateInProgress ? Hd146818Constants.UpdateInProgress : 0));
            case Hd146818Constants.StatusC:
                var causes = _registers[address];
                _registers[address] = 0;
                UpdateIrq();
                PublishNextClockEvent();
                return causes;
            case Hd146818Constants.StatusD:
                if (_powerSense) _registers[address] = Hd146818Constants.ValidRam;
                return _registers[address];
            default:
                // During the disconnected-calendar interval these data are unspecified by Hitachi.
                // Returning the stored bytes is one deterministic value, not a guaranteed stable read.
                return _registers[address];
        }
    }

    public void WriteRegister(int address, byte value)
    {
        address &= Hd146818Constants.AddressMask;
        if (address is Hd146818Constants.StatusC or Hd146818Constants.StatusD || address < Hd146818Constants.StatusA && !CalendarDataAvailable) return;
        var previous = _registers[address];
        if (address is Hd146818Constants.Seconds or Hd146818Constants.StatusA) value &= Hd146818Constants.SevenBits;
        if (address == Hd146818Constants.StatusB)
        {
            if ((value & Hd146818Constants.StopUpdates) != 0 && Variant != Hd146818Variant.Hd146818A)
                value &= unchecked((byte)~Hd146818Constants.UpdateInterruptEnable);
            if (_reset) value &= unchecked((byte)~Hd146818Constants.ResetClearedEnables);
        }
        _registers[address] = value;
        if (address == Hd146818Constants.StatusA)
        {
            var previousDivider = (previous & Hd146818Constants.DividerMask) >> Hd146818Constants.DividerShift;
            if (Divider != previousDivider)
            {
                _dividerOrigin = _halfClocks;
                AbortUpdate();
                RestartUpdatePhase();
            }
            PublishClockOutputs();
            PublishNextClockEvent();
        }
        if (address == Hd146818Constants.StatusB)
        {
            if ((value & Hd146818Constants.StopUpdates) != 0) AbortUpdate();
            if ((previous & Hd146818Constants.StopUpdates) != 0 && (value & Hd146818Constants.StopUpdates) == 0)
            {
                PrepareCalendarInitialization();
                RestartUpdatePhase();
            }
            UpdateIrq();
            PublishClockOutputs();
            PublishNextClockEvent();
        }
    }

    private void RestartUpdatePhase()
    {
        // Figure 10/15: first UIP at 500 ms minus one half-period of the 32768-Hz stage (15.26 us).
        _nextUip = _halfClocks + DividerPeriod - DividerPeriod / Hd146818Constants.LowFrequency;
    }

    private void AbortUpdate()
    {
        _updateInProgress = false;
        _updateEnd = long.MaxValue;
    }

    private void CompleteUpdate()
    {
        IncrementCalendar();
        if (!_reset)
        {
            _registers[Hd146818Constants.StatusC] |= Hd146818Constants.UpdateFlag;
            if (AlarmMatches()) _registers[Hd146818Constants.StatusC] |= Hd146818Constants.AlarmFlag;
        }
        AbortUpdate();
        _nextUip += (long)DividerPeriod * Hd146818Constants.HalfClocksPerCycle;
    }

    private void UpdateIrq()
    {
        var active = !_reset && (_registers[Hd146818Constants.StatusC] & _registers[Hd146818Constants.StatusB] & Hd146818Constants.InterruptCauses) != 0;
        _registers[Hd146818Constants.StatusC] = (byte)((_registers[Hd146818Constants.StatusC] & Hd146818Constants.InterruptCauses) | (active ? Hd146818Constants.InterruptFlag : 0));
        if (active == _irq) return;
        _irq = active;
        IrqChanged?.Invoke(active);
    }

    public void SetReset(bool asserted)
    {
        if (_reset == asserted) return;
        _reset = asserted;
        if (asserted)
        {
            _registers[Hd146818Constants.StatusB] &= unchecked((byte)~Hd146818Constants.ResetClearedEnables);
            _registers[Hd146818Constants.StatusC] = 0;
        }
        UpdateIrq();
        PublishClockOutputs();
        PublishNextClockEvent();
    }

    public void SetPowerSense(bool high)
    {
        _powerSense = high;
        if (!high) _registers[Hd146818Constants.StatusD] = 0;
    }

    public byte[] Export() => _registers.ToArray();

    public void Import(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Hd146818Constants.RegisterCount) throw new ArgumentException(nameof(bytes));
        for (var address = 0; address < Hd146818Constants.RegisterCount; address++) WriteRegister(address, bytes[address]);
    }
}
