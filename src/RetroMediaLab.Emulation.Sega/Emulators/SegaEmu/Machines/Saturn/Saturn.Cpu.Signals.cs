using System.Collections.Concurrent;
using System.Threading;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnMachine
{
    private enum CpuSignalKind { Interrupt, Capture, Nmi }

    private readonly ConcurrentQueue<(CpuSignalKind Kind, int Vector, int Level)> _masterSignals = new();
    private readonly ConcurrentQueue<(CpuSignalKind Kind, int Vector, int Level)> _slaveSignals = new();
    private int _masterExecutionThread = Environment.CurrentManagedThreadId;
    private int _slaveExecutionThread = Environment.CurrentManagedThreadId;

    private void SendMasterInterrupt(int vector, int level)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _masterExecutionThread))
        {
            _masterSignals.Enqueue((CpuSignalKind.Interrupt, vector, level));
            return;
        }
        DrainMasterSignals();
        _master.SendInterrupt(vector, level);
    }

    private void SendMasterNmi()
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _masterExecutionThread))
        {
            _masterSignals.Enqueue((CpuSignalKind.Nmi, 0, 0));
            return;
        }
        DrainMasterSignals();
        _master.Nmi();
    }

    private void SendSlaveInterrupt(int vector, int level)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _slaveExecutionThread))
        {
            _slaveSignals.Enqueue((CpuSignalKind.Interrupt, vector, level));
            return;
        }
        DrainSlaveSignals();
        _slave.SendInterrupt(vector, level);
    }

    private void DrainMasterSignals()
    {
        while (_masterSignals.TryDequeue(out var interrupt))
            if (interrupt.Kind == CpuSignalKind.Capture) _masterMemory.InputCaptureWriteWord(0, 0);
            else if (interrupt.Kind == CpuSignalKind.Nmi) _master.Nmi();
            else _master.SendInterrupt(interrupt.Vector, interrupt.Level);
    }

    private void CaptureMasterCpu(uint address, ushort value)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _masterExecutionThread))
        {
            _masterSignals.Enqueue((CpuSignalKind.Capture, 0, 0));
            return;
        }
        DrainMasterSignals();
        _masterMemory.InputCaptureWriteWord(address, value);
    }

    private void CaptureSlaveCpu(uint address, ushort value)
    {
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _slaveExecutionThread))
        {
            _slaveSignals.Enqueue((CpuSignalKind.Capture, 0, 0));
            return;
        }
        DrainSlaveSignals();
        _slaveMemory.InputCaptureWriteWord(address, value);
    }

    private void DrainSlaveSignals()
    {
        while (_slaveSignals.TryDequeue(out var interrupt))
            if (interrupt.Kind == CpuSignalKind.Capture) _slaveMemory.InputCaptureWriteWord(0, 0);
            else _slave.SendInterrupt(interrupt.Vector, interrupt.Level);
    }

    private void ExecuteMasterCpu(uint cycles)
    {
        Volatile.Write(ref _masterExecutionThread, Environment.CurrentManagedThreadId);
        DrainMasterSignals();
        _master.Execute(_masterMemory, cycles);
    }

    private void ExecuteSlaveCpu(uint cycles)
    {
        Volatile.Write(ref _slaveExecutionThread, Environment.CurrentManagedThreadId);
        DrainSlaveSignals();
        _slave.Execute(_slaveMemory, cycles);
    }
}
