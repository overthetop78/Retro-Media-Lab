using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void LoadLogicalCacheLine(uint start, int first, int line)
    {
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) AbortCacheFill();
        uint a0 = start + (uint)first, a1 = start + (uint)((first + 4) & 15);
        uint a2 = start + (uint)((first + 8) & 15), a3 = start + (uint)((first + 12) & 15);
        int w0 = _external.WaitStates(a0, false), w1 = _external.WaitStates(a1, false);
        int w2 = _external.WaitStates(a2, false), w3 = _external.WaitStates(a3, false);
        if (generation != _signalGeneration) AbortCacheFill();
        if ((w0 | w1 | w2 | w3) < 0) throw new InvalidOperationException("Negative cache-fill wait duration.");
        ulong clocks = 4UL + (uint)w0 + (uint)w1 + (uint)w2 + (uint)w3;
        bool coalesce = !_external.IsTimedAccess(a0) && !_external.IsTimedAccess(a1)
            && !_external.IsTimedAccess(a2) && !_external.IsTimedAccess(a3)
            && clocks <= int.MaxValue && _nextPeripheralEvent > Ticks + clocks
            && _external.NextEventCycle > Ticks + clocks && _external.CyclesUntilEvent > (long)clocks;
        if (generation != _signalGeneration) AbortCacheFill();
        uint d0, d1, d2, d3;
        if (coalesce)
        {
            d0 = _external.Fetch32(a0); if (generation != _signalGeneration) AbortCacheFill();
            d1 = _external.Fetch32(a1); if (generation != _signalGeneration) AbortCacheFill();
            d2 = _external.Fetch32(a2); if (generation != _signalGeneration) AbortCacheFill();
            d3 = _external.Fetch32(a3); if (generation != _signalGeneration) AbortCacheFill();
            Cpu.Idle((int)clocks); if (generation != _signalGeneration) AbortCacheFill();
        }
        else
        {
            d0 = ReadLogicalCacheWord(a0, w0, generation);
            d1 = ReadLogicalCacheWord(a1, w1, generation);
            d2 = ReadLogicalCacheWord(a2, w2, generation);
            d3 = ReadLogicalCacheWord(a3, w3, generation);
        }
        int offset = line << 4;
        BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(offset + first, 4), d0);
        BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(offset + ((first + 4) & 15), 4), d1);
        BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(offset + ((first + 8) & 15), 4), d2);
        BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(offset + ((first + 12) & 15), 4), d3);
    }

    private uint ReadLogicalCacheWord(uint address, int waits, uint generation)
    {
        uint delay = 1u + (uint)waits;
        while (delay != 0)
        {
            int part = (int)Math.Min(delay, int.MaxValue); Cpu.Idle(part); delay -= (uint)part;
            if (generation != _signalGeneration) AbortCacheFill();
        }
        uint value = _external.Fetch32(address);
        if (generation != _signalGeneration) AbortCacheFill();
        return value;
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private void AbortCacheFill()
    {
        if (_executingCpu) AbortCpuTransition();
        throw new InvalidOperationException("The cache fill was superseded by a host reset or restore.");
    }
}
