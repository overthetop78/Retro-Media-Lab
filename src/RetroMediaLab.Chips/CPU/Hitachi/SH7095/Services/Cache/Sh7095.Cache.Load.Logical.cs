using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void LoadLogicalCacheLine(uint start, int first, int line)
    {
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) AbortCacheFill();
        Span<uint> delays = stackalloc uint[4];
        Span<uint> words = stackalloc uint[4];
        ulong clocks = 0;
        bool coalesce = true;
        for (int i = 0; i < 4; i++)
        {
            uint address = start + (uint)((first + i * 4) & 15);
            int waits = _external.WaitStates(address, false);
            if (waits < 0) throw new InvalidOperationException("A cache-fill wait duration cannot be negative.");
            delays[i] = 1u + (uint)waits; clocks += delays[i];
            coalesce &= !_external.IsTimedAccess(address);
        }
        coalesce &= clocks <= int.MaxValue && _nextPeripheralEvent > Ticks + clocks
            && _external.NextEventCycle > Ticks + clocks && _external.CyclesUntilEvent > (long)clocks;
        for (int i = 0; i < 4; i++)
        {
            if (!coalesce)
            {
                uint delay = delays[i];
                while (delay != 0)
                {
                    int part = (int)Math.Min(delay, int.MaxValue); Cpu.Idle(part); delay -= (uint)part;
                    if (generation != _signalGeneration) AbortCacheFill();
                }
            }
            words[i] = _external.Fetch32(start + (uint)((first + i * 4) & 15));
            if (generation != _signalGeneration) AbortCacheFill();
        }
        if (coalesce)
        {
            Cpu.Idle((int)clocks);
            if (generation != _signalGeneration) AbortCacheFill();
        }
        for (int i = 0; i < 4; i++)
            BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(line * 16 + ((first + i * 4) & 15), 4), words[i]);
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private void AbortCacheFill()
    {
        if (_executingCpu) AbortCpuTransition();
        throw new InvalidOperationException("The cache fill was superseded by a host reset or restore.");
    }
}
