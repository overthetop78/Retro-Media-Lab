using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809 : IDisposable
{
    private PortableFrontend? _portable6809Frontend;
    private bool _portable6809Enabled;
    private bool _portable6809Disposed;

    public bool UseDynarec
    {
        get => _portable6809Enabled;
        set
        {
            ObjectDisposedException.ThrowIf(_portable6809Disposed, this);
            _portable6809Frontend?.AssertCanDispose();
            if (value) _ = Dynarec.HostTarget.Current;
            _portable6809Enabled = value;
            AbandonPortable6809Continuation();
            _portable6809ReplayPost = false;
        }
    }

    private void RunPortable6809Instruction()
    {
        ObjectDisposedException.ThrowIf(_portable6809Disposed, this);
        (_portable6809Frontend ??= new PortableFrontend(this)).RunInstruction();
    }

    /// <summary>Releases native resources on their owner thread while retaining the CPU state.</summary>
    /// <summary>Exécute des instructions entières jusqu'à la prochaine échéance de la carte.</summary>
    public void RunInstructionsWhile(Func<bool> canContinue)
    {
        ObjectDisposedException.ThrowIf(_portable6809Disposed, this);
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!_portable6809Enabled)
        {
            while (canContinue()) Step();
            return;
        }
        var frontend = _portable6809Frontend ??= new PortableFrontend(this);
        while (canContinue())
        {
            try { frontend.RunInstruction(canContinue); }
            catch (ResetAcceptedException) { }
        }
    }

    public void ReleaseExecutionResources()
    {
        ObjectDisposedException.ThrowIf(_portable6809Disposed, this);
        if (_portable6809Frontend is not { } frontend) return;
        frontend.AssertCanDispose();
        frontend.Dispose();
        _portable6809Frontend = null;
    }

    public void Dispose()
    {
        if (_portable6809Disposed) return;
        // Vérifier avant le finally : un refus pendant l'exécution ne doit pas oublier le moteur actif.
        _portable6809Frontend?.AssertCanDispose();
        _portable6809Frontend?.Dispose();
        _portable6809Frontend = null;
        _portable6809Words = null;
        _portable6809Enabled = false;
        _portable6809ReplayPost = false;
        AbandonPortable6809Continuation();
        _portable6809Disposed = true;
    }
}
