using Adc7002Constants = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants;
using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Interfaces;
using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Enums;

namespace RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Services;

/// <summary>Interface numérique du convertisseur intégrateur µPD7002 ; EOC actif bas.</summary>
public sealed partial class Adc7002 : IAdc7002
{
    public const int RegisterAddressMask = Adc7002Constants.RegisterMask;

    private readonly Action<bool> _endOfConversion;
    private readonly long _eightBitTicks;
    private readonly long _twelveBitTicks;
    private readonly long _longIntegrationTicks;
    private readonly bool _externalClock;
    private readonly ushort[] _channels = new ushort[Adc7002Constants.ChannelCount];
    private long _remaining;
    private ushort _sample;
    private ushort _result;
    private byte _status;
    private byte _command;

    /// <param name="clockHz">Fréquence de l'appelant Tick/Advance, indépendante de celle du convertisseur.</param>
    /// <param name="conversionClockHz">Horloge X0/X1 ; zéro permet de la fournir explicitement avec Clock.</param>
    public Adc7002(Action<bool> endOfConversion, int clockHz = Adc7002Constants.DefaultClockHz,
        int conversionClockHz = Adc7002Constants.DefaultConversionClockHz)
    {
        ArgumentNullException.ThrowIfNull(endOfConversion);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clockHz);
        ArgumentOutOfRangeException.ThrowIfNegative(conversionClockHz);
        _endOfConversion = endOfConversion;
        InputClockFrequency = clockHz;
        ConversionClockFrequency = conversionClockHz;
        _externalClock = conversionClockHz == 0;
        _eightBitTicks = ConversionTicks(Adc7002Constants.EightBitConversionClocks, clockHz, conversionClockHz);
        _twelveBitTicks = ConversionTicks(Adc7002Constants.TwelveBitConversionClocks, clockHz, conversionClockHz);
        _longIntegrationTicks = ConversionTicks(Adc7002Constants.LongIntegrationClocks, clockHz, conversionClockHz);
    }

    public bool EndOfConversionHigh => (_status & Adc7002Constants.Busy) != 0;
    public bool Flag => (_status & Adc7002Constants.FlagMask) != 0;
    public bool Converting => _remaining != 0;
    public bool TestMode { get; private set; }

    public void Reset()
    {
        _remaining = 0;
        _sample = _result = 0;
        _status = 0;
        _command = 0;
        _phase = Adc7002Phase.Idle;
        _charge = _integratedTicks = 0;
        TestMode = false;
        _writeActive = false;
        _endOfConversion(false);
        PublishClockEvent();
    }

    public void SetChannel(int channel, ushort value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(channel);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(channel, Adc7002Constants.ChannelCount);
        if (channel == (_command & Adc7002Constants.ChannelMask) && _phase == Adc7002Phase.Integration)
            AccumulateInput();
        _channels[channel] = value;
    }

    public byte Read(int register) => (register & Adc7002Constants.RegisterMask) switch
    {
        Adc7002Constants.StatusRegister => _status,
        Adc7002Constants.HighRegister => ReadHigh(),
        _ => (byte)(_result & Adc7002Constants.LowMask)
    };

    public void Write(int register, byte value)
    {
        register &= Adc7002Constants.RegisterMask;
        if (register == Adc7002Constants.TestRegister)
        {
            // NEC ne spécifie pas les données de conversion après cet accès de fabrication.
            TestMode = true;
            return;
        }
        if (register != Adc7002Constants.StatusRegister) return;
        TestMode = false;
        var previousEoc = EndOfConversionHigh;
        PrepareCommand(value);
        StartConversion();
        if (!previousEoc) _endOfConversion(true);
    }

    public void Tick()
    {
        _inputClockCount++;
        if (_remaining <= 0 || --_remaining != 0) return;
        EndPhase();
        PublishClockEvent();
    }

    public void Advance(int cycles)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cycles);
        var until = checked(_inputClockCount + cycles);
        if (_remaining <= 0 || cycles == 0) { _inputClockCount = until; return; }
        while (_remaining > 0 && cycles >= _remaining)
        {
            cycles -= (int)_remaining;
            _inputClockCount += _remaining;
            _remaining = 0;
            EndPhase();
        }
        if (_remaining != 0) _remaining -= cycles;
        _inputClockCount = until;
        PublishClockEvent();
    }

    public void Clock()
    {
        if (_remaining >= 0 || ++_remaining != 0) return;
        EndPhase();
        PublishClockEvent();
    }

    private void Complete()
    {
        _phase = Adc7002Phase.Idle;
        _result = _sample;
        _status = (byte)(_command | Adc7002Constants.Complete | ((_result & Adc7002Constants.ResultStatusMask) >> Adc7002Constants.ResultStatusShift));
        _endOfConversion(false);
    }

    private byte ReadHigh()
    {
        var value = (byte)(_result >> Adc7002Constants.HighShift);
        if (!EndOfConversionHigh)
        {
            _status |= Adc7002Constants.Busy;
            _endOfConversion(true);
        }
        return value;
    }

    private void PrepareCommand(byte value)
    {
        _remaining = 0;
        _phase = Adc7002Phase.Idle;
        _charge = _integratedTicks = 0;
        _command = (byte)(value & Adc7002Constants.CommandMask);
        _status = (byte)((_status & Adc7002Constants.PreviousConversionStatusMask) | Adc7002Constants.Busy);
        TestMode = false;
    }

    // Première frontière d'entrée atteignant la durée nominale : jamais d'EOC anticipé.
    // Le mode long soustrait les échéances arrondies, au lieu d'arrondir ses phases séparément.
    private static long ConversionTicks(int clocks, int hostHz, int conversionHz) => conversionHz == 0
        ? clocks
        : ((long)clocks * hostHz + conversionHz - 1) / conversionHz;
}
