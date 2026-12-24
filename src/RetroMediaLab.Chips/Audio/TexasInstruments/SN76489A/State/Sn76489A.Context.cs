using RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Contracts;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Copie indépendante ; ne produit ni horloge ni changement de sortie.</summary>
    public Sn76489AState CaptureState() => new()
    {
        FormatVersion = StateFormatVersion,
        Periods = (int[])_periods.Clone(),
        Counts = (int[])_counts.Clone(),
        Amplitudes = (int[])_amplitudes.Clone(),
        Levels = (bool[])_levels.Clone(),
        Divider = _divider,
        Selected = _selected,
        Noise = _noise,
        NoisePeriod = _noisePeriod,
        Shift = _shift,
        TransferClocks = _transferClocks,
        WaitingForWrite = _waitingForWrite,
        BusData = _busData,
        ChipSelected = _chipSelected,
        WriteEnabled = _writeEnabled,
        Output = _output,
        ReadyAssertDelayNanoseconds = _readyAssertDelay,
        ReadyOutput = _readyOutput,
        DirectTransfer = _directTransfer,
        ClockHigh = _clockHigh,
        InputClockCount = _inputClockCount,
        TimeNanoseconds = TimeNanoseconds,
        ReadyDueNanoseconds = _readyDue
    };

    /// <summary>Restaure les phases et le bus sans remplacer le récepteur de sortie.</summary>
    /// <remarks>Restauration silencieuse : le propriétaire rétablit ses observations de sortie
    /// et son éventuelle source d’horloge externe avec le reste du montage.</remarks>
    public void RestoreState(Sn76489AState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (_publishing) throw new InvalidOperationException();
        if (state.FormatVersion != StateFormatVersion
            || state.Periods?.Length != ToneChannels || state.Counts?.Length != ChannelCount
            || state.Amplitudes?.Length != ChannelCount || state.Levels?.Length != ToneChannels)
            throw new ArgumentException(null, nameof(state));
        if (state.ReadyAssertDelayNanoseconds != _readyAssertDelay || state.TimeNanoseconds < 0
            || state.InputClockCount < 0 || state.ReadyDueNanoseconds < state.TimeNanoseconds
            || state.Divider is < 0 or >= ClockDivider || state.Selected is < 0 or > RegisterMask
            || state.Noise is < 0 or > NoiseControlMask || state.NoisePeriod is < 1 or > MaximumGeneratorPeriod
            || state.Shift is < 0 or > NoiseShiftMask || state.TransferClocks is < 0 or > TransferClocks
            || state.Periods.Any(value => value is < 0 or > MaximumTonePeriod)
            || state.Counts.Any(value => value is < 0 or > MaximumGeneratorPeriod)
            || state.Amplitudes.Any(value => !AmplitudeTable.Contains(value)))
            throw new ArgumentException(null, nameof(state));
        int tonePeriod = state.Periods[ToneChannels - 1];
        int noisePeriod = (state.Noise & NoiseRateMask) == NoiseToneRate
            ? ToneNoisePeriodMultiplier * (tonePeriod == 0 ? ZeroPeriod : tonePeriod)
            : 1 << (FixedNoisePeriodShift + (state.Noise & NoiseRateMask));
        if (state.NoisePeriod != noisePeriod)
            throw new ArgumentException(null, nameof(state));
        if (state.WaitingForWrite && (!state.ChipSelected || state.WriteEnabled
            || state.DirectTransfer || state.TransferClocks != 0))
            throw new ArgumentException(null, nameof(state));
        bool target = (!state.WaitingForWrite && state.TransferClocks == 0) || (!state.ChipSelected && !state.DirectTransfer);
        int output = (state.Levels[0] ? state.Amplitudes[0] : 0)
            + (state.Levels[1] ? state.Amplitudes[1] : 0)
            + (state.Levels[2] ? state.Amplitudes[2] : 0)
            + ((state.Shift & NoiseOutputBit) != 0 ? state.Amplitudes[NoiseChannel] : 0);
        if (state.Output != output || (state.ReadyOutput && !target && state.ReadyDueNanoseconds is null)
            || (!state.ReadyOutput && target) || (state.ReadyDueNanoseconds is not null
            && (!state.ReadyOutput || target || _readyAssertDelay == 0)))
            throw new ArgumentException(null, nameof(state));
        state.Periods.CopyTo(_periods, 0);
        state.Counts.CopyTo(_counts, 0);
        state.Amplitudes.CopyTo(_amplitudes, 0);
        state.Levels.CopyTo(_levels, 0);
        _divider = state.Divider;
        _selected = state.Selected;
        _noise = state.Noise;
        _noisePeriod = state.NoisePeriod;
        _shift = state.Shift;
        _transferClocks = state.TransferClocks;
        _waitingForWrite = state.WaitingForWrite;
        _busData = state.BusData;
        _chipSelected = state.ChipSelected;
        _writeEnabled = state.WriteEnabled;
        _output = state.Output;
        _readyOutput = state.ReadyOutput;
        _publishedReadyOutput = state.ReadyOutput;
        _directTransfer = state.DirectTransfer;
        _clockHigh = state.ClockHigh;
        _inputClockCount = state.InputClockCount;
        TimeNanoseconds = state.TimeNanoseconds;
        _readyDue = _announcedReadyDue = state.ReadyDueNanoseconds;
        _hasClockSource = false;
    }
}
