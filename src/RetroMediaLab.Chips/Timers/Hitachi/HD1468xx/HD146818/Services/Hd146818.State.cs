using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;
using Hd146818Constants = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;

public sealed partial class Hd146818
{
    public Hd146818State CaptureState() => new()
    {
        Version = Hd146818Constants.StateVersion,
        ReferenceFrequency = ReferenceFrequency,
        ClockFrequency = ClockFrequency,
        Variant = Variant,
        Registers = (byte[])_registers.Clone(),
        Reset = _reset,
        PowerSense = _powerSense,
        Irq = _irq,
        SquareWave = _squareWave,
        ClockOut = _clockOut,
        ClockFrequencySelect = _clockFrequencySelect,
        UpdateInProgress = _updateInProgress,
        NextUip = _nextUip,
        UpdateEnd = _updateEnd,
        HalfClocks = _halfClocks,
        DividerOrigin = _dividerOrigin,
        ReferenceClock = _referenceClock,
        BusAddress = _busAddress,
        BusAddressStrobe = _busAddressStrobe,
        BusDataStrobe = _busDataStrobe,
        BusIntelMode = _busIntelMode,
        BusReading = _busReading,
        BusWriting = _busWriting,
        Standby = _standby,
        StandbyPin = _standbyPin,
        StandbySample = _standbySample,
        MotorolaMode = _motorolaMode,
        BusReadData = _busReadData,
        InitialMonthLength = _initialMonthLength,
        AutumnAdjustmentDone = _autumnAdjustmentDone,
    };

    public void RestoreState(Hd146818State state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != Hd146818Constants.StateVersion || state.ReferenceFrequency != ReferenceFrequency
            || state.ClockFrequency != ClockFrequency || state.Variant != Variant
            || state.Registers?.Length != _registers.Length || state.HalfClocks < 0
            || state.ReferenceClock < 0 || state.DividerOrigin < 0 || state.DividerOrigin > state.HalfClocks
            || state.NextUip < 0 || state.UpdateEnd < 0 || (uint)state.BusAddress > Hd146818Constants.AddressMask
            || state.InitialMonthLength is < 28 or > 31)
            throw new ArgumentException(nameof(state));
        bool oldIrq = _irq, oldSquareWave = _squareWave, oldClockOut = _clockOut;
        state.Registers.CopyTo(_registers, 0);
        _reset = state.Reset;
        _powerSense = state.PowerSense;
        _irq = state.Irq;
        _squareWave = state.SquareWave;
        _clockOut = state.ClockOut;
        _clockFrequencySelect = state.ClockFrequencySelect;
        _updateInProgress = state.UpdateInProgress;
        _nextUip = state.NextUip;
        _updateEnd = state.UpdateEnd;
        _halfClocks = state.HalfClocks;
        _dividerOrigin = state.DividerOrigin;
        _referenceClock = state.ReferenceClock;
        _busAddress = state.BusAddress;
        _busAddressStrobe = state.BusAddressStrobe;
        _busDataStrobe = state.BusDataStrobe;
        _busIntelMode = state.BusIntelMode;
        _busReading = state.BusReading;
        _busWriting = state.BusWriting;
        _standby = state.Standby;
        _standbyPin = state.StandbyPin;
        _standbySample = state.StandbySample;
        _motorolaMode = state.MotorolaMode;
        _busReadData = state.BusReadData;
        _initialMonthLength = state.InitialMonthLength;
        _autumnAdjustmentDone = state.AutumnAdjustmentDone;
        if (oldIrq != _irq) IrqChanged?.Invoke(_irq);
        if (oldSquareWave != _squareWave) _squareWaveChanged?.Invoke(_squareWave);
        if (oldClockOut != _clockOut) _clockOutChanged?.Invoke(_clockOut);
        _publishedNextClockEvent = NextClockEvent;
        NextClockEventChanged?.Invoke(_publishedNextClockEvent);
    }
}
