using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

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
                throw new InvalidOperationException(N.StateError);
            if (value && !Native.Platform.IsSupported)
                throw new PlatformNotSupportedException(N.PlatformError);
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

    private bool TryBusNative(N.Point point)
    {
        if (!_busJitEnabled) return false;
        if (BusJitClosing) return true;
        if (point == N.Point.BusCompleted && BusJitRequiresSample)
            _ = _bus.SampledData;
        _busJitFrontend ??= new BusPortableFrontend(this);
        _busJitFrontend.Execute(point);
        return true;
    }

    private void BusCycleCompleted()
    {
        if (!TryBusNative(N.Point.BusCompleted)) BusCycleCompletedInterpreted();
    }
    private void CompleteInternal()
    {
        if (!TryBusNative(N.Point.InternalCompleted)) CompleteInternalInterpreted();
    }

    private void InvalidateBusJitAfterRestore()
    {
        _busJitPoint = N.Point.None;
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
            _busJitPoint = N.Point.None;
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

    public void Dispose()
    {
        if (_busJitDisposed || _busJitDisposePending) return;
        _busJitFrontend?.EnsureOwner();
        _busJitDisposePending = true;
        if (_busJitFrontend?.IsRunning == true) _busJitFrontend.RequestStop();
        TryCompleteBusJitDisposal();
    }
}
