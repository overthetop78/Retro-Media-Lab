using System.Collections.Concurrent;
using System.Threading;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Services;

internal sealed partial class Master512Board
{
    private enum TubeSignalKind { Reset, Dma, Irq, CardReset }
    private readonly record struct TubeSignal(TubeSignalKind Kind, bool Asserted);
    private ConcurrentQueue<TubeSignal>? _pendingSignals;
    private int _executionOwner = Environment.CurrentManagedThreadId;

    internal void BindExecutionOwner()
    {
        Volatile.Write(ref _executionOwner, Environment.CurrentManagedThreadId);
        ApplyPendingSignals();
    }

    internal void ReleaseExecutionResources() => _cpu.ReleaseExecutionResources();
    internal void RequestReset() => RouteSignal(TubeSignalKind.CardReset, true);

    private void RouteSignal(TubeSignalKind kind, bool asserted)
    {
        var signal = new TubeSignal(kind, asserted);
        if (Environment.CurrentManagedThreadId == Volatile.Read(ref _executionOwner))
        {
            ApplyPendingSignals();
            ApplySignal(signal);
            return;
        }
        var pending = Volatile.Read(ref _pendingSignals);
        if (pending is null)
        {
            var created = new ConcurrentQueue<TubeSignal>();
            pending = Interlocked.CompareExchange(ref _pendingSignals, created, null) ?? created;
        }
        pending.Enqueue(signal);
    }

    private void ApplyPendingSignals()
    {
        var pending = Volatile.Read(ref _pendingSignals);
        if (pending is null) return;
        while (pending.TryDequeue(out var signal)) ApplySignal(signal);
    }

    private void ApplySignal(TubeSignal signal)
    {
        switch (signal.Kind)
        {
            case TubeSignalKind.Reset: _cpu.SetReset(signal.Asserted); break;
            case TubeSignalKind.Dma: _cpu.SetDmaRequest(TubeDmaChannel, signal.Asserted); break;
            case TubeSignalKind.Irq: _cpu.SetExternalInterrupt(TubeInterruptPin, signal.Asserted); break;
            case TubeSignalKind.CardReset: ResetCore(); break;
        }
    }
}
