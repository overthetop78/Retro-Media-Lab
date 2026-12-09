using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions
            .AggressiveInlining)]
    private long DivideChipClockCeiling(long value)
    {
        if (value <= 0)
            return 0;

        if (_chipClockRatio == 1)
            return value;

        if (_chipClockRatio == 2)
            return (value >> 1) + (value & 1);

        return (value - 1) / _chipClockRatio + 1;
    }

    private long? SerialReadClocksToEvent()
    {
        if (!GroupSerialReadClocks ||
            _serialPhase == SerialPhase.Writing)
        {
            return 1;
        }

        long? next = _awaitingData
            ? Math.Max(1, _serialRequestTicks)
            : null;

        if (!_serialClockStarted)
            return next;

        long remaining =
            _serialBitPeriod - _serialFraction;

        long bitCycles = Math.Max(
            1, DivideChipClockCeiling(remaining));

        return next.HasValue
            ? Math.Min(next.Value, bitCycles)
            : bitCycles;
    }

    private void AdvanceQuietSerialReadClocks(long cycles)
    {
        if (_readPulseSeen &&
            _readPulseGap < _serialBitPeriod)
        {
            long remaining =
                _serialBitPeriod - _readPulseGap;

            long toSaturation =
                DivideChipClockCeiling(remaining);

            _readPulseGap +=
                Math.Min(cycles, toSaturation) *
                _chipClockRatio;
        }

        if (_awaitingData)
            _serialRequestTicks -= (int)cycles;

        if (_serialClockStarted)
            _serialFraction += cycles * _chipClockRatio;
    }
}
