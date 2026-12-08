using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private enum CpuTransition : byte { None, PowerOn, Manual, Restore }
    private CpuTransition _cpuTransition;
    private byte[]? _pendingCpuContext;
    private ulong _elapsedClocks;

    private sealed class CpuTransitionException : Exception { }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void AbortCpuTransition() => throw new CpuTransitionException();

    private void RequestCpuReset(Sh7095ResetType type)
    {
        if (_executingCpu || _processingPhysicalBus || _inDma || _inDackSignal)
        {
            _pendingCpuContext = null;
            _cpuTransition = type == Sh7095ResetType.Manual ? CpuTransition.Manual : CpuTransition.PowerOn;
            if (_executingCpu) Cpu.YieldExecution();
        }
        else Cpu.Reset(type == Sh7095ResetType.Manual, Ticks);
    }

    private void RequestCpuRestore(ReadOnlySpan<byte> context)
    {
        if (_executingCpu)
        {
            _pendingCpuContext = context.ToArray();
            _cpuTransition = CpuTransition.Restore;
            Cpu.YieldExecution();
        }
        else Cpu.LoadContext(context);
    }

    private void CompleteCpuTransition()
    {
        CpuTransition transition = _cpuTransition;
        if (transition == CpuTransition.None) return;
        byte[]? context = _pendingCpuContext;
        _cpuTransition = CpuTransition.None; _pendingCpuContext = null;
        if (transition == CpuTransition.Restore) Cpu.LoadContext(context!);
        else Cpu.Reset(transition == CpuTransition.Manual, Ticks);
        UpdateInterrupt(); SchedulePeripheralEvent(); Cpu.SynchronizeBusClock();
    }
}
