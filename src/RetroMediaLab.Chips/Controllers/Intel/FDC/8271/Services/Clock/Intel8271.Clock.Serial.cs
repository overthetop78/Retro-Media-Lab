using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private long? SerialReadClocksToEvent()
    {
        // Writes can publish a pulse on each controller cycle. Keep their exact
        // scalar path, as well as the reference path used by differential checks.
        if (!GroupSerialReadClocks || _serialPhase == SerialPhase.Writing) return 1;
        long? next = _awaitingData ? Math.Max(1, _serialRequestTicks) : null;
        if (_serialClockStarted)
        {
            var remaining = (long)_clock * Constants.Intel8271Constants.ChipCyclesPerBit - _serialFraction;
            var bitCycles = Math.Max(1, (remaining + _chipClock - 1) / _chipClock);
            next = next.HasValue ? Math.Min(next.Value, bitCycles) : bitCycles;
        }
        return next;
    }

    private void AdvanceQuietSerialReadClocks(long cycles)
    {
        // Only arithmetic updates before the next bit/timeout are represented.
        // Input changes are still applied after AdvanceTo by the physical wiring.
        var bitPeriod = (long)_clock * Constants.Intel8271Constants.ChipCyclesPerBit;
        if (_readPulseSeen && _readPulseGap < bitPeriod)
        {
            var toSaturation = (bitPeriod - _readPulseGap + _chipClock - 1) / _chipClock;
            _readPulseGap += Math.Min(cycles, toSaturation) * _chipClock;
        }
        if (_awaitingData) _serialRequestTicks -= (int)cycles;
        if (_serialClockStarted) _serialFraction += cycles * _chipClock;
    }
}
