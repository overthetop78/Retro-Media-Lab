using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186 : IDisposable
{
    private PortableFrontend? _portable80186Frontend;
    private bool _portable80186Enabled;
    private bool _portable80186Disposed;

    public bool UseDynarec
    {
        get => _portable80186Enabled;
        set
        {
            ObjectDisposedException.ThrowIf(_portable80186Disposed, this);
            _portable80186Frontend?.AssertCanDispose();
            if (value) _ = Dynarec.HostTarget.Current;
            _portable80186Enabled = value;
            AbandonPortable80186();
        }
    }

    private void RunPortable80186Step()
    {
        ObjectDisposedException.ThrowIf(_portable80186Disposed, this);
        (_portable80186Frontend ??= new PortableFrontend(this)).RunInstruction();
    }

    private void ResetPortable80186()
    {
        // Un callback de bus peut activer RES pendant l'instruction existante.
        // Conserver alors ses opérandes locaux et sa continuation, comme le chemin interprété.
        if (_portable80186Frontend?.IsRunning != true) AbandonPortable80186();
    }

    /// <summary>Releases native execution resources on their owner thread while retaining CPU state.</summary>
    public void ReleaseExecutionResources()
    {
        ObjectDisposedException.ThrowIf(_portable80186Disposed, this);
        if (_portable80186Frontend is not { } frontend) return;
        frontend.AssertCanDispose();
        frontend.Dispose();
        _portable80186Frontend = null;
    }

    public void Dispose()
    {
        if (_portable80186Disposed) return;
        _portable80186Frontend?.AssertCanDispose();
        try { _portable80186Frontend?.Dispose(); }
        finally
        {
            AbandonPortable80186();
            _portable80186Frontend = null;
            _portable80186Words = null;
            _portable80186FetchHistory = null;
            _portable80186Enabled = false;
            _portable80186Disposed = true;
        }
    }
}
