using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;

internal sealed partial class Mega32X
{
    private readonly object _cpuTransactionGate = new();
    private readonly ulong[] _cpuReached = new ulong[2];
    private readonly bool[] _cpuFinished = new bool[2];
    private bool _parallelCpuSlice;
    private ExceptionDispatchInfo? _parallelCpuFailure;
    private ulong? _sharedSignalCycle;

    private void BeginParallelCpuSlice()
    {
        lock (_cpuTransactionGate)
        {
            for (int cpu = 0; cpu < _cpuReached.Length; cpu++)
            {
                _cpuReached[cpu] = _cpus[cpu]!.Cycles;
                _cpuFinished[cpu] = false;
            }
            _parallelCpuFailure = null;
            _parallelCpuSlice = true;
        }
    }

    private void PublishCpuProgress(int cpu)
    {
        if (!_parallelCpuSlice) return;
        lock (_cpuTransactionGate)
        {
            _cpuReached[cpu] = Math.Max(_cpuReached[cpu], _cpus[cpu]!.Cycles);
            Monitor.PulseAll(_cpuTransactionGate);
        }
    }

    private void AdvanceParallelCpuBus(int cpu)
    {
        PublishCpuProgress(cpu);
        DrainCpuSignals(cpu);
        lock (_cpuTransactionGate)
        {
            ulong common = Math.Min(_cpuReached[0], _cpuReached[1]);
            long time = checked((long)_cpuOriginMaster * 3 + (long)common * 7 - (long)_epoch * 3);
            if (time < MarsInterface.NextEventTime || time < 0) return;
            ulong? previous = _sharedSignalCycle;
            _sharedSignalCycle = common;
            try { MarsInterface.UpdateAtMasterClockThirds(time); }
            finally { _sharedSignalCycle = previous; }
        }
    }

    private void CompleteParallelCpu(int cpu, Exception? failure)
    {
        lock (_cpuTransactionGate)
        {
            if (failure is not null)
                _parallelCpuFailure ??= ExceptionDispatchInfo.Capture(failure);
            _cpuReached[cpu] = Math.Max(_cpuReached[cpu], _cpus[cpu]!.Cycles);
            _cpuFinished[cpu] = true;
            Monitor.PulseAll(_cpuTransactionGate);
        }
    }

    private void EndParallelCpuSlice()
    {
        lock (_cpuTransactionGate)
        {
            _parallelCpuSlice = false;
            _sharedSignalCycle = null;
            Monitor.PulseAll(_cpuTransactionGate);
        }
    }

    private CpuTransaction EnterCpuTransaction(int cpu)
    {
        if (!_parallelCpuSlice) return default;
        Monitor.Enter(_cpuTransactionGate);
        try
        {
            ulong at = _cpus[cpu]!.Cycles;
            _cpuReached[cpu] = Math.Max(_cpuReached[cpu], at);
            Monitor.PulseAll(_cpuTransactionGate);
            int other = 1 - cpu;
            while (_parallelCpuSlice && !_cpuFinished[other] &&
                (cpu == 0 ? _cpuReached[other] < at : _cpuReached[other] <= at))
            {
                _parallelCpuFailure?.Throw();
                Monitor.Wait(_cpuTransactionGate);
            }
            _parallelCpuFailure?.Throw();
            ulong? previous = _sharedSignalCycle;
            _sharedSignalCycle = at;
            return new(this, previous);
        }
        catch
        {
            Monitor.Exit(_cpuTransactionGate);
            throw;
        }
    }

    private readonly struct CpuTransaction(Mega32X owner, ulong? previous) : IDisposable
    {
        public void Dispose()
        {
            if (owner is null) return;
            owner._sharedSignalCycle = previous;
            Monitor.Exit(owner._cpuTransactionGate);
        }
    }
}
