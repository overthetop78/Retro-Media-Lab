using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502 : IDisposable
{
    private PortableFrontend? _portableFrontend;
    private bool _portableRequested;
    private bool _portableDisposed;

    public bool UseDynarec
    {
        get => _portableRequested;
        set
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            if (_portableRequested == value) return;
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
        if (!_portableRequested || _portableInterpreting || !Native.Platform.IsSupported)
            return false;
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        (_portableFrontend ??= new PortableFrontend(this)).RunOnePhase();
        return true;
    }

    public void RunWhile(Func<bool> canContinue)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!_portableRequested || !Native.Platform.IsSupported)
        {
            while (canContinue()) Step();
            return;
        }
        (_portableFrontend ??= new PortableFrontend(this)).RunWhile(canContinue);
    }

    /// <summary>Exécution par instruction entière, pour un ordonnanceur acceptant la même frontière que Step.</summary>
    internal void RunInstructionsWhile(Func<bool> canContinue)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed, this);
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!_portableRequested || !Native.Platform.IsSupported)
        {
            while (canContinue()) Step();
            return;
        }
        (_portableFrontend ??= new PortableFrontend(this)).RunWhile(canContinue, atomicInstructions: true);
        if (!AtInstructionBoundary) Step();
    }

    private void InvalidatePortable6502()
        => _portableFrontend?.Invalidate();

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
