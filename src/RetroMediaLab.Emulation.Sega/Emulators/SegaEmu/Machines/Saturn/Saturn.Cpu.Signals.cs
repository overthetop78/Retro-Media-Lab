using System.Collections.Concurrent;
using System.Threading;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnMachine
{
    private enum CpuSignalKind { Interrupt, Capture, Nmi }
    private readonly ConcurrentQueue<(CpuSignalKind Kind, int Vector, int Level)> _masterSignals = new();
    private readonly ConcurrentQueue<(CpuSignalKind Kind, int Vector, int Level)> _slaveSignals = new();
    private readonly List<(int Vector, int Level)> _masterPendingInterrupts = new(50);
    private readonly List<(int Vector, int Level)> _slavePendingInterrupts = new(50);
    private int _masterExecutionThread = Environment.CurrentManagedThreadId;
    private int _slaveExecutionThread = Environment.CurrentManagedThreadId;
    private SaturnCpuExecutionBudget _masterCpuBudget, _slaveCpuBudget;
    private uint _masterLastExecutedClocks, _slaveLastExecutedClocks;
    private bool _masterExecutionStopped, _slaveExecutionStopped;

    private static void QueueCpuInterrupt(List<(int Vector, int Level)> pending, int vector, int level)
    {
        vector = unchecked((byte)vector);
        level = unchecked((byte)level);
        foreach (var interrupt in pending)
            if (interrupt.Vector == vector) return;
        pending.Add((vector, level));
        // Retain the previous vector de-duplication and priority/tie ordering.
        for (int first = 0; first < pending.Count - 1; first++)
            for (int second = first + 1; second < pending.Count; second++)
                if (pending[first].Level > pending[second].Level)
                    (pending[first], pending[second]) = (pending[second], pending[first]);
    }

    private void PublishMasterInterrupt()
    {
        if (_master is null) return;
        var interrupt = _masterPendingInterrupts.Count == 0 ? (Vector: 0, Level: 0) : _masterPendingInterrupts[^1];
        _master.SetExternalInterrupt(interrupt.Level, interrupt.Vector);
    }

    private void PublishSlaveInterrupt()
    {
        if (_slave is null) return;
        var interrupt = _slavePendingInterrupts.Count == 0 ? (Vector: 0, Level: 0) : _slavePendingInterrupts[^1];
        _slave.SetExternalInterrupt(interrupt.Level, interrupt.Vector);
    }

    private void AcknowledgeMasterInterrupt(int level, int vector)
    {
        for (int index = _masterPendingInterrupts.Count - 1; index >= 0; index--)
            if (_masterPendingInterrupts[index] == (vector, level)) { _masterPendingInterrupts.RemoveAt(index); break; }
        PublishMasterInterrupt();
    }

    private void AcknowledgeSlaveInterrupt(int level, int vector)
    {
        for (int index = _slavePendingInterrupts.Count - 1; index >= 0; index--)
            if (_slavePendingInterrupts[index] == (vector, level)) { _slavePendingInterrupts.RemoveAt(index); break; }
        PublishSlaveInterrupt();
    }

    private void SendMasterInterrupt(int vector, int level)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _masterExecutionThread))
        {
            _masterSignals.Enqueue((CpuSignalKind.Interrupt, vector, level));
            return;
        }
        DrainMasterSignals();
        QueueCpuInterrupt(_masterPendingInterrupts, vector, level);
        PublishMasterInterrupt();
    }

    private void SendMasterNmi()
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _masterExecutionThread))
        {
            _masterSignals.Enqueue((CpuSignalKind.Nmi, 0, 0));
            return;
        }
        DrainMasterSignals();
        PulseMasterNmi();
    }

    private void PulseMasterNmi()
    {
        _master.SetNmiInput(false);
        _master.SetNmiInput(true);
    }

    private void SendSlaveInterrupt(int vector, int level)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _slaveExecutionThread))
        {
            _slaveSignals.Enqueue((CpuSignalKind.Interrupt, vector, level));
            return;
        }
        DrainSlaveSignals();
        QueueCpuInterrupt(_slavePendingInterrupts, vector, level);
        PublishSlaveInterrupt();
    }

    private void DrainMasterSignals()
    {
        while (_masterSignals.TryDequeue(out var signal))
            if (signal.Kind == CpuSignalKind.Capture) _master.CaptureTimerInput();
            else if (signal.Kind == CpuSignalKind.Nmi) PulseMasterNmi();
            else QueueCpuInterrupt(_masterPendingInterrupts, signal.Vector, signal.Level);
        PublishMasterInterrupt();
    }

    private void CaptureMasterCpu(uint address, ushort value)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _masterExecutionThread))
        {
            _masterSignals.Enqueue((CpuSignalKind.Capture, 0, 0));
            return;
        }
        DrainMasterSignals();
        _master.CaptureTimerInput();
    }

    private void CaptureSlaveCpu(uint address, ushort value)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _slaveExecutionThread))
        {
            _slaveSignals.Enqueue((CpuSignalKind.Capture, 0, 0));
            return;
        }
        DrainSlaveSignals();
        _slave.CaptureTimerInput();
    }

    private void DrainSlaveSignals()
    {
        while (_slaveSignals.TryDequeue(out var signal))
            if (signal.Kind == CpuSignalKind.Capture) _slave.CaptureTimerInput();
            else QueueCpuInterrupt(_slavePendingInterrupts, signal.Vector, signal.Level);
        PublishSlaveInterrupt();
    }

    private static uint ExecuteCpuSlice(Sh7095 cpu, uint clocks, ref SaturnCpuExecutionBudget budget, out bool stopped)
    {
        stopped = false;
        budget.Request(clocks);
        while (budget.PendingClocks is > 0 and var pending)
        {
            int consumed = cpu.Execute(pending);
            budget.Account(consumed);
            if (cpu.ExecutionStopped) { stopped = true; break; }
            if (consumed == 0) break;
        }
        return clocks - (uint)Math.Min((ulong)clocks, budget.RemainingClocks);
    }

    private void ExecuteMasterCpu(uint cycles)
    {
        Volatile.Write(ref _masterExecutionThread, Environment.CurrentManagedThreadId);
        DrainMasterSignals();
        _masterLastExecutedClocks = ExecuteCpuSlice(_master, cycles, ref _masterCpuBudget, out _masterExecutionStopped);
    }

    private void ExecuteSlaveCpu(uint cycles)
    {
        Volatile.Write(ref _slaveExecutionThread, Environment.CurrentManagedThreadId);
        DrainSlaveSignals();
        _slaveLastExecutedClocks = ExecuteCpuSlice(_slave, cycles, ref _slaveCpuBudget, out _slaveExecutionStopped);
    }
}
