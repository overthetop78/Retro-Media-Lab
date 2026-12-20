using System.Runtime.ExceptionServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnMachine
{
    private readonly bool _useCpuWorkers;
    private readonly object? _cpuBusGate;
    private ExecutionWorker? _masterWorker, _slaveWorker;

    private IExecutionWork CreateMasterWork()
    {
        Volatile.Write(ref _masterExecutionThread, Environment.CurrentManagedThreadId);
        return new ManagedExecution((budget, _) =>
        {
            ExecuteMasterCpu(checked((uint)budget));
            return new(_masterLastExecutedClocks, _masterExecutionStopped);
        }, _master.RequestExecutionExit, _master.ReleaseExecutionResources);
    }

    private IExecutionWork CreateSlaveWork()
    {
        Volatile.Write(ref _slaveExecutionThread, Environment.CurrentManagedThreadId);
        return new ManagedExecution((budget, _) =>
        {
            ExecuteSlaveCpu(checked((uint)budget));
            return new(_slaveLastExecutedClocks, _slaveExecutionStopped);
        }, _slave.RequestExecutionExit, _slave.ReleaseExecutionResources);
    }

    private void EnsureCpuWorkers()
    {
        if (_masterWorker is not null) return;
        bool ready = false;
        try
        {
            _masterWorker = new(CreateMasterWork, "Saturn master SH-2");
            _slaveWorker = new(CreateSlaveWork, "Saturn slave SH-2");
            _masterWorker.Start();
            _slaveWorker.Start();
            ready = true;
        }
        finally { if (!ready) CloseCpuWorkers(); }
    }

    private void ExecuteCpuPair(uint cycles)
    {
        if (!_useCpuWorkers)
        {
            ExecuteMasterCpu(cycles);
            if (_slaveRunning) ExecuteSlaveCpu(cycles);
            return;
        }
        EnsureCpuWorkers();
        if (cycles == 0)
        {
            _masterWorker!.InvokeOwner(_ => ExecuteMasterCpu(0));
            if (_slaveRunning) _slaveWorker!.InvokeOwner(_ => ExecuteSlaveCpu(0));
            return;
        }
        // A hardware slice is indivisible here. Pause and stop finish this bounded
        // slice before the scheduler advances peripherals or changes CPU state.
        long masterSequence = 0, slaveSequence = 0;
        Exception? failure = null;
        try
        {
            masterSequence = _masterWorker!.Dispatch(cycles);
            if (_slaveRunning) slaveSequence = _slaveWorker!.Dispatch(cycles);
        }
        catch (Exception error) { failure = error; }
        finally
        {
            try { if (masterSequence != 0) _masterWorker!.WaitCompletion(masterSequence); }
            catch (Exception error) { Record(error); }
            finally
            {
                try { if (slaveSequence != 0) _slaveWorker!.WaitCompletion(slaveSequence); }
                catch (Exception error) { Record(error); }
            }
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
        void Record(Exception error)
            => failure = failure is null ? error : new AggregateException(failure, error);
    }

    private void CloseCpuWorkers()
    {
        Exception? failure = null;
        try { _masterWorker?.Dispose(); }
        catch (Exception error) { failure = error; }
        finally
        {
            _masterWorker = null;
            try { _slaveWorker?.Dispose(); }
            catch (Exception error)
            {
                failure = failure is null ? error : new AggregateException(failure, error);
            }
            finally
            {
                _slaveWorker = null;
                Volatile.Write(ref _masterExecutionThread, Environment.CurrentManagedThreadId);
                Volatile.Write(ref _slaveExecutionThread, Environment.CurrentManagedThreadId);
            }
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    private bool HandleCpuBios(Sh7095 cpu, bool slave)
    {
        if (_biosEmulator is null) return false;
        if (_cpuBusGate is null) return _biosEmulator.HandleFunction(new SaturnChipBiosCpu(cpu), new SaturnChipBiosMemory(cpu), slave);
        lock (_cpuBusGate) return _biosEmulator.HandleFunction(new SaturnChipBiosCpu(cpu), new SaturnChipBiosMemory(cpu), slave);
    }
}
