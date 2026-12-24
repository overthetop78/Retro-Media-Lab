using System.Threading;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;

internal sealed partial class Mega32X
{
    private readonly record struct CpuSignal(CpuSignalKind Kind, int First, int Second, ulong At = 0);
    private readonly PriorityQueue<CpuSignal, (ulong At, long Sequence)>[] _cpuSignals = [new(), new()];
    private readonly int[] _cpuSignalCounts = new int[2];
    private long _cpuSignalSequence;
    private readonly int[] _cpuSignalOwners =
        [Environment.CurrentManagedThreadId, Environment.CurrentManagedThreadId];

    private void RouteCpuSignal(int cpu, CpuSignal signal)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _cpuSignalOwners[cpu]))
        {
            ulong at = 0;
            if (_parallelCpuSlice)
            {
                if (Monitor.IsEntered(_cpuTransactionGate) && _sharedSignalCycle is { } shared)
                    at = shared;
                else
                    for (int source = 0; source < _cpuSignalOwners.Length; source++)
                        if (Environment.CurrentManagedThreadId == Volatile.Read(ref _cpuSignalOwners[source]))
                            at = _cpus[source]!.Cycles;
                // Instructions can overrun a scheduler interval. Publish their
                // signals by that interval's endpoint, as a machine scheduling policy.
                at = Math.Min(at, _targetSh2);
            }
            lock (_cpuTransactionGate)
            {
                signal = signal with { At = at };
                _cpuSignals[cpu].Enqueue(signal, (at, checked(++_cpuSignalSequence)));
                Volatile.Write(ref _cpuSignalCounts[cpu], _cpuSignals[cpu].Count);
                Monitor.PulseAll(_cpuTransactionGate);
            }
            return;
        }
        DrainCpuSignals(cpu);
        ApplyCpuSignal(cpu, signal);
    }

    private void ApplyCpuSignal(int cpu, CpuSignal signal)
    {
        var core = _cpus[cpu]!;
        switch (signal.Kind)
        {
            case CpuSignalKind.Serial:
                core.ReceiveSerial(checked((byte)signal.First));
                break;
            case CpuSignalKind.Dreq:
                core.SetDreq(signal.First, signal.Second != 0);
                break;
            case CpuSignalKind.DreqPulse:
                // SetDreq receives qualified logical assertions, not raw pin timings.
                // Rearm its edge detector for each request occurrence.
                core.SetDreq(signal.First, false);
                core.SetDreq(signal.First, true);
                break;
            case CpuSignalKind.Interrupt:
                core.SetExternalInterrupt(signal.First, signal.Second);
                break;
            case CpuSignalKind.ClearCodeCache:
                core.ClearCodeCache();
                break;
        }
    }

    private void DrainCpuSignals(int cpu)
    {
        while (Volatile.Read(ref _cpuSignalCounts[cpu]) != 0)
        {
            CpuSignal signal;
            lock (_cpuTransactionGate)
            {
                if (!_cpuSignals[cpu].TryPeek(out signal, out _) || signal.At > _cpus[cpu]!.Cycles)
                    return;
                _cpuSignals[cpu].Dequeue();
                Volatile.Write(ref _cpuSignalCounts[cpu], _cpuSignals[cpu].Count);
            }
            ApplyCpuSignal(cpu, signal);
        }
    }

    private bool CpuSignalsEmpty(int cpu) => Volatile.Read(ref _cpuSignalCounts[cpu]) == 0;

    private ulong CpuEventDeadline(int cpu)
    {
        if (!_useCpuOwnerWorkers) return PwmDeadlineSh2;
        lock (_cpuTransactionGate)
            return _cpuSignals[cpu].TryPeek(out _, out var priority)
                ? Math.Min(priority.At, PwmDeadlineSh2) : PwmDeadlineSh2;
    }

    private void RequestPwmDma()
    {
        for (int cpu = 0; cpu < _cpus.Length; cpu++)
            if (_cpus[cpu] is not null)
                RouteCpuSignal(cpu, new(CpuSignalKind.DreqPulse, 1, 0));
    }

    private void SendMasterSerial(byte value)
        => RouteCpuSignal(1, new(CpuSignalKind.Serial, value, 0));

    private void SendSlaveSerial(byte value)
        => RouteCpuSignal(0, new(CpuSignalKind.Serial, value, 0));

    private void ResetCpuSignals()
    {
        lock (_cpuTransactionGate)
            for (int cpu = 0; cpu < _cpuSignals.Length; cpu++)
            {
                _cpuSignals[cpu].Clear();
                Volatile.Write(ref _cpuSignalCounts[cpu], 0);
            }
    }
}
