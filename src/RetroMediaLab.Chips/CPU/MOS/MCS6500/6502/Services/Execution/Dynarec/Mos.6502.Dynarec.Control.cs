using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502 : IDisposable
{
    private PortableFrontend? _portableFrontend;
    private bool _portableRequested;
    private bool _portableDisposed;
    private long _portableClockTarget;
    private Func<bool>? _portableClockPending;
    private int _nativeBlockInstructionLimit = Cpu6502CompilationConstants.DefaultBlockInstructions;

    /// <summary>Maximum instructions per native region; zero uses the single-instruction path.</summary>
    public int NativeBlockInstructionLimit
    {
        get => _nativeBlockInstructionLimit;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            if (value == _nativeBlockInstructionLimit) return;
            ReleaseExecutionResources();
            _nativeBlockInstructionLimit = value;
        }
    }

    public bool UseDynarec
    {
        get => _portableRequested;
        set
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            if (_portableRequested == value) return;
            if (value) _ = Dynarec.HostTarget.Current;
            if (!value)
            {
                _portableFrontend?.Dispose();
                _portableFrontend = null;
            }
            _portableRequested = value;
        }
    }

    private bool RunPortableClockPhase()
    {
        if (!_portableRequested || _portableInterpreting)
            return false;
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        (_portableFrontend ??= new PortableFrontend(this)).RunOnePhase();
        return true;
    }

    public void RunWhile(Func<bool> canContinue)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!_portableRequested)
        {
            while (canContinue()) Step();
            return;
        }
        (_portableFrontend ??= new PortableFrontend(this)).RunWhile(canContinue);
    }

    /// <summary>Avance par cycles Clock jusqu'à l'échéance, sans compléter l'instruction en cours.</summary>
    public void RunClockCyclesUntil(long target)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        if (Cycles >= target) return;
        if (!_portableRequested)
        {
            while (Cycles < target) Clock();
            return;
        }
        PortableFrontend frontend = _portableFrontend ??= new PortableFrontend(this);
        frontend.AssertCanDispose();
        _portableClockTarget = target;
        _portableClockPending ??= ClockTargetPending;
        frontend.RunWhile(_portableClockPending);
    }

    private bool ClockTargetPending() => Cycles < _portableClockTarget;

    /// <summary>Exécution par instruction entière, pour un ordonnanceur acceptant la même frontière que Step.</summary>
    public void RunInstructionsWhile(Func<bool> canContinue)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!_portableRequested)
        {
            while (canContinue()) Step();
            return;
        }
        (_portableFrontend ??= new PortableFrontend(this)).RunWhile(canContinue, atomicInstructions: true);
        if (!AtInstructionBoundary) Step();
    }

    private void InvalidatePortable6502()
        => _portableFrontend?.Invalidate();

    /// <summary>Releases native resources on their owner thread while retaining the CPU state.</summary>
    public void ReleaseExecutionResources()
    {
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        if (_portableFrontend is not { } frontend) return;
        frontend.AssertCanDispose();
        frontend.Dispose();
        _portableFrontend = null;
    }

    public void Dispose()
    {
        if (_portableDisposed) return;
        _portableFrontend?.AssertCanDispose();
        try { _portableFrontend?.Dispose(); }
        finally
        {
            try { FinishPortableClock(); }
            finally
            {
                try { SetMemoryLock(false); }
                finally
                {
                    _portableFrontend = null;
                    _portableWords = null;
                    _portableRequested = false;
                    _portableDisposed = true;
                }
            }
        }
    }
}
