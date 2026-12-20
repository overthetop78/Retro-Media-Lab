using System.Threading;
using System.Runtime.ExceptionServices;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;

internal sealed partial class Mega32X
{
    private readonly bool _useCpuOwnerWorkers;
    private readonly ExecutionWorker?[] _cpuOwnerWorkers = new ExecutionWorker?[2];
    private readonly ulong[] _cpuOwnerTargets = new ulong[2];

    private void EnsureCpuOwnerWorkers()
    {
        if (!_useCpuOwnerWorkers || _cpuOwnerWorkers[0] is not null) return;
        bool ready = false;
        try
        {
            for (int index = 0; index < _cpuOwnerWorkers.Length; index++)
            {
                int cpu = index;
                var worker = new ExecutionWorker(() => CreateCpuOwnerWork(cpu), $"32X SH-2 {cpu}");
                _cpuOwnerWorkers[cpu] = worker;
                worker.Start();
            }
            ready = true;
        }
        finally { if (!ready) CloseCpuOwnerWorkers(); }
    }

    private IExecutionWork CreateCpuOwnerWork(int cpu)
    {
        Volatile.Write(ref _cpuSignalOwners[cpu], Environment.CurrentManagedThreadId);
        // The scheduler supplies one bounded hardware interval to each owner.
        return new ManagedExecution((_, cancellationToken) =>
        {
            Exception? failure = null;
            try
            {
                RunProcessorCore(cpu, _cpuOwnerTargets[cpu], cancellationToken);
                var chip = _cpus[cpu]!;
                return new(chip.Cycles >= _cpuOwnerTargets[cpu] ? 1UL : 0UL,
                    cancellationToken.IsCancellationRequested || chip.ExecutionStopped);
            }
            catch (Exception error) { failure = error; throw; }
            finally { CompleteParallelCpu(cpu, failure); }
        }, () => _cpus[cpu]!.RequestExecutionExit(), () =>
        {
            try { DrainCpuSignals(cpu); }
            finally { _cpus[cpu]!.ReleaseExecutionResources(); }
        });
    }

    private void RunCpuOwners(ulong target)
    {
        if (!_useCpuOwnerWorkers)
        {
            for (int cpu = 0; cpu < _cpus.Length; cpu++) RunProcessor(cpu, target);
            return;
        }
        EnsureCpuOwnerWorkers();
        if (_cpus[0]!.Cycles >= target && _cpus[1]!.Cycles >= target &&
            CpuSignalsEmpty(0) && CpuSignalsEmpty(1)) return;
        _cpuOwnerTargets[0] = _cpuOwnerTargets[1] = target;
        BeginParallelCpuSlice();
        long masterSequence = 0, slaveSequence = 0;
        Exception? failure = null;
        try
        {
            try
            {
                masterSequence = _cpuOwnerWorkers[0]!.Dispatch(1);
                slaveSequence = _cpuOwnerWorkers[1]!.Dispatch(1);
            }
            catch (Exception error)
            {
                failure = error;
                if (masterSequence == 0) CompleteParallelCpu(0, error);
                if (slaveSequence == 0) CompleteParallelCpu(1, error);
            }
            try { if (masterSequence != 0) _cpuOwnerWorkers[0]!.WaitCompletion(masterSequence); }
            catch (Exception error) { Record(error); }
            finally
            {
                try { if (slaveSequence != 0) _cpuOwnerWorkers[1]!.WaitCompletion(slaveSequence); }
                catch (Exception error) { Record(error); }
            }
        }
        finally { EndParallelCpuSlice(); }
        if (failure is null)
            for (int index = 0; index < _cpuSignals.Length; index++)
            {
                int cpu = index;
                if (!CpuSignalsEmpty(cpu)) _cpuOwnerWorkers[cpu]!.InvokeOwner(_ => DrainCpuSignals(cpu));
            }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
        void Record(Exception error)
            => failure = failure is null ? error : new AggregateException(failure, error);
    }

    private void RunProcessor(int cpu, ulong target)
    {
        if (Volatile.Read(ref _running[cpu])) return;
        if (!_useCpuOwnerWorkers)
        {
            RunProcessorCore(cpu, target);
            return;
        }
        if (_cpus[cpu]!.Cycles >= target && CpuSignalsEmpty(cpu)) return;
        _cpuOwnerTargets[cpu] = target;
        ExecutionWorker worker = _cpuOwnerWorkers[cpu]!;
        long sequence = worker.Dispatch(1);
        worker.WaitCompletion(sequence);
    }

    private void CloseCpuOwnerWorkers()
    {
        Exception? failure = null;
        // Request both exits before waiting for either owner to terminate.
        for (int cpu = 0; cpu < _cpuOwnerWorkers.Length; cpu++)
        {
            try { _cpuOwnerWorkers[cpu]?.RequestStop(); }
            catch (Exception error) { Record(error); }
        }
        try { _cpuOwnerWorkers[0]?.Dispose(); }
        catch (Exception error) { Record(error); }
        finally
        {
            _cpuOwnerWorkers[0] = null;
            try { _cpuOwnerWorkers[1]?.Dispose(); }
            catch (Exception error)
            {
                Record(error);
            }
            finally
            {
                _cpuOwnerWorkers[1] = null;
                for (int cpu = 0; cpu < _cpuSignalOwners.Length; cpu++)
                    Volatile.Write(ref _cpuSignalOwners[cpu], Environment.CurrentManagedThreadId);
            }
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
        void Record(Exception error)
            => failure = failure is null ? error : new AggregateException(failure, error);
    }
}
