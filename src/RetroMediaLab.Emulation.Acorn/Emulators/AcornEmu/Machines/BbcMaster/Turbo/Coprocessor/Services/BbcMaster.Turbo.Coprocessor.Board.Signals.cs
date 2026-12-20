using System.Collections.Concurrent;
using System.Threading;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Services;

internal sealed partial class TurboBoard
{
    private enum TubeSignalKind { Irq, Nmi, Reset, CardReset }
    private readonly record struct TubeSignal(TubeSignalKind Kind, bool Asserted);
    private ConcurrentQueue<TubeSignal>? _pendingSignals;
    private int _executionOwner = Environment.CurrentManagedThreadId;
    private bool _irqLevel, _nmiLevel;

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
            case TubeSignalKind.Irq: _irqLevel = signal.Asserted; _cpu.SetIrq(signal.Asserted); break;
            case TubeSignalKind.Nmi: _nmiLevel = signal.Asserted; _cpu.SetNmi(signal.Asserted); break;
            case TubeSignalKind.Reset: _resetHeld = signal.Asserted; _cpu.SetReset(signal.Asserted); break;
            case TubeSignalKind.CardReset: ResetCore(); break;
        }
    }
}
