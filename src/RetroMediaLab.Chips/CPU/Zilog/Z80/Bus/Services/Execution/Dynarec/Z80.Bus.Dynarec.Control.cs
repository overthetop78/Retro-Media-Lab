using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80 : IDisposable
{
    private BusPortableFrontend? _busJitFrontend;
    private bool _busJitEnabled, _busJitDisposed, _busJitDisposePending;
    private int _busJitDeliveries;

    public bool UseDynarec
    {
        get => _busJitEnabled;
        set
        {
            ObjectDisposedException.ThrowIf(_busJitDisposed || _busJitDisposePending, this);
            _busJitFrontend?.EnsureOwner();
            if (_busJitDeliveries != 0 || _insideClock || _publishingDeadline || _bus.IsPublishing)
                throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            if (value) _ = Dynarec.HostTarget.Current;
            _busJitEnabled = value;
        }
    }

    private void BeginBusJitDelivery()
    {
        ObjectDisposedException.ThrowIf(_busJitDisposed || _busJitDisposePending, this);
        _busJitFrontend?.EnsureOwner();
        _busJitDeliveries = checked(_busJitDeliveries + 1);
    }
    private void EndBusJitDelivery()
    {
        _busJitDeliveries--;
        TryCompleteBusJitDisposal();
    }
    private bool BusJitClosing => _busJitDisposePending || _busJitDisposed;

    private bool TryBusNative(Z80BusCompilationConstants.Point point)
    {
        if (!_busJitEnabled) return false;
        if (BusJitClosing) return true;
        if (point == Z80BusCompilationConstants.Point.BusCompleted && BusJitRequiresSample)
            _ = _bus.SampledData;
        _busJitFrontend ??= new BusPortableFrontend(this);
        _busJitFrontend.Execute(point);
        return true;
    }

    private void BusCycleCompleted()
    {
        if (!TryBusNative(Z80BusCompilationConstants.Point.BusCompleted)) BusCycleCompletedInterpreted();
    }
    private void CompleteInternal()
    {
        if (!TryBusNative(Z80BusCompilationConstants.Point.InternalCompleted)) CompleteInternalInterpreted();
    }

    private void InvalidateBusJitAfterRestore()
    {
        _busJitPoint = Z80BusCompilationConstants.Point.None;
        _busJitFrontend?.Invalidate();
    }

    private void TryCompleteBusJitDisposal()
    {
        if (!_busJitDisposePending || _busJitDisposed || _busJitDeliveries != 0
            || _busJitFrontend?.IsRunning == true || _insideClock || _publishingDeadline
            || _bus.IsPublishing || _drivingClockSource)
            return;
        try { _busJitFrontend?.Dispose(); }
        finally
        {
            _busJitFrontend = null;
            _busJitWords = null;
            _busJitPoint = Z80BusCompilationConstants.Point.None;
            _busJitEnabled = false;
            _busJitDisposed = true;
            _busJitDisposePending = false;
            _deadlineListener = null;
            _bus.NextEventNanosecondsChanged = null;
            _bus.PinsChanged = null;
            _hasClockSource = false;
            _clockInput = default;
        }
    }

    /// <summary>Releases native resources on their owner thread while retaining the bus sequencer.</summary>
    public void ReleaseExecutionResources()
    {
        ObjectDisposedException.ThrowIf(_busJitDisposed || _busJitDisposePending, this);
        if (_busJitFrontend is not { } frontend) return;
        frontend.EnsureOwner();
        if (_busJitDeliveries != 0 || frontend.IsRunning || _insideClock
            || _publishingDeadline || _bus.IsPublishing || _drivingClockSource)
            throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
        frontend.Dispose();
        _busJitFrontend = null;
    }

    public void Dispose()
    {
        if (_busJitDisposed || _busJitDisposePending) return;
        _busJitFrontend?.EnsureOwner();
        _busJitDisposePending = true;
        if (_busJitFrontend?.IsRunning == true) _busJitFrontend.RequestStop();
        TryCompleteBusJitDisposal();
    }
}
