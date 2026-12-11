namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    public void AdvanceDecoder(int cycle)
    {
        while (true)
        {
            int deadline = _decoder.Deadline;
            uint generation = _signalGeneration;
            if (!AdvanceDecoderWork(cycle, out Lc8951SectorFormat format)) return;
            PublishDecoderInterrupt(deadline, monitor: false, format, cycle);
            if (generation != _signalGeneration) return;
        }
    }

    private bool AdvanceDecoderWork(int cycle, out Lc8951SectorFormat format)
    {
        format = Lc8951SectorFormat.Unknown;
        ExpireDecoderInterrupt(cycle);
        if (!_decoder.Active || unchecked(cycle - _decoder.Deadline) < 0) return false;
        int deadline = _decoder.Deadline;
        if (!CompleteDecoderBlock()) return false;
        format = _decoder.Format;
        if (GetDecoderMode(cdc.ctrl[Control0Index]) == Lc8951DecoderMode.RepeatedCorrection)
            BeginRepeatedCorrection(deadline);
        return true;
    }

    public int CyclesUntilDecoderEvent(int cycle, int maximum)
    {
        if (_decoder.Active)
            maximum = Math.Min(maximum, Math.Max(0, unchecked(_decoder.Deadline - cycle)));
        if ((cdc.stat[StatusValidationIndex] & StatusNotValidated) == 0)
            maximum = Math.Min(maximum, Math.Max(0, unchecked(cdc.cycles[IrqCycleIndex] - cycle)));
        return maximum;
    }

    public void RebaseCycles(int cycles)
    {
        cdc.cycles[DmaCycleIndex] = unchecked(cdc.cycles[DmaCycleIndex] - cycles);
        cdc.cycles[IrqCycleIndex] = unchecked(cdc.cycles[IrqCycleIndex] - cycles);
        _decoder.Deadline = unchecked(_decoder.Deadline - cycles);
        _decoder.BlockCycle = unchecked(_decoder.BlockCycle - cycles);
        if (_serialState is { HasWordCycle: true } serial)
            serial.WordCycle = unchecked(serial.WordCycle - cycles);
    }

    private int NextBlockCycle(int cycle)
    {
        long ticks = (long)_clockFrequency + _decoder.BlockRemainder;
        int duration = (int)(ticks / DecoderBlocksPerSecond);
        _decoder.BlockRemainder = (int)(ticks % DecoderBlocksPerSecond);
        return unchecked(cycle + duration);
    }

    private void ExpireDecoderInterrupt(int cycle)
    {
        if ((cdc.stat[StatusValidationIndex] & StatusNotValidated) != 0
            || unchecked(cycle - cdc.cycles[IrqCycleIndex]) < 0) return;
        cdc.ifstat |= DecoderInterrupt;
        cdc.irq &= DecoderInterruptClear;
        cdc.stat[StatusValidationIndex] |= StatusNotValidated;
    }

    private void PublishDecoderInterrupt(int cycle, bool monitor, Lc8951SectorFormat format = Lc8951SectorFormat.Unknown, int? observedCycle = null)
    {
        int microseconds = monitor ? MonitorInterruptMicroseconds
            : format == Lc8951SectorFormat.Mode2Form2
                ? Form2InterruptMicroseconds : DataInterruptMicroseconds;
        int duration = (int)(((long)_clockFrequency * microseconds + MicrosecondsPerSecond - 1) / MicrosecondsPerSecond);
        cdc.cycles[IrqCycleIndex] = unchecked(cycle + duration);
        cdc.stat[StatusValidationIndex] &= unchecked((byte)~StatusNotValidated);
        cdc.ifstat &= DecoderInterruptClear;
        byte previous = cdc.irq;
        cdc.irq = (byte)(~cdc.ifstat & cdc.ifctrl & InterruptMask);
        int currentCycle = sub_cycles;
        if (observedCycle is int observed && unchecked(observed - currentCycle) > 0)
            currentCycle = observed;
        if (unchecked(currentCycle - cdc.cycles[IrqCycleIndex]) >= 0)
        {
            ExpireDecoderInterrupt(currentCycle);
            return;
        }
        if (previous != 0 || cdc.irq == 0) return;
        if (_serialState is not { } serial)
        {
            _bus.RequestInterrupt();
            return;
        }
        uint generation = _signalGeneration;
        bool decoding = serial.Decoding;
        serial.Decoding = true;
        try { _bus.RequestInterrupt(); }
        finally { if (generation == _signalGeneration) serial.Decoding = decoding; }
    }
}
