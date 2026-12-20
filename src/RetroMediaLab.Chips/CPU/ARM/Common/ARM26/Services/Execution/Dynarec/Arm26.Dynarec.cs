using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26 : IDisposable
{
    private PortableFrontend? _portableFrontend;
    private bool _dynarecRequested;
    private bool _nativeDisposed;

    public bool UseDynarec
    {
        get => _dynarecRequested;
        set
        {
            ObjectDisposedException.ThrowIf(_nativeDisposed, this);
            if (value == _dynarecRequested)
                return;
            if (value) _ = Dynarec.HostTarget.Current;
            if (!value)
            {
                // Ne détacher qu'après fermeture effective ; un appel depuis le
                // mauvais thread doit laisser le propriétaire retrouver sa session.
                _portableFrontend?.Dispose();
                _portableFrontend = null;
            }
            _dynarecRequested = value;
        }
    }

    public long NativeInstructions { get; private set; }
    public long CompiledInstructions { get; private set; }

    public void RunWhile(Func<bool> canContinue)
    {
        ObjectDisposedException.ThrowIf(_nativeDisposed, this);
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!_dynarecRequested)
        {
            while (canContinue())
                ExecuteOneInterpreted();
            return;
        }
        (_portableFrontend ??= new PortableFrontend(this)).RunWhile(canContinue);
    }

    private void ExecuteOneInterpreted()
    {
        if (TryBeginInstruction(out uint instruction)
            && InstructionConditionPassed(instruction))
        {
            Execute(instruction);
        }
    }

    private void InvalidatePortableCode()
        => _portableFrontend?.Invalidate();

    /// <summary>Releases native resources on their owner thread while retaining the CPU state and execution mode.</summary>
    public void ReleaseExecutionResources()
    {
        ObjectDisposedException.ThrowIf(_nativeDisposed, this);
        if (_portableFrontend is not { } frontend) return;
        frontend.Dispose();
        _portableFrontend = null;
    }

    public void Dispose()
    {
        if (_nativeDisposed)
            return;
        try
        {
            _portableFrontend?.Dispose();
        }
        finally
        {
            // PortableFrontend.Dispose ferme le moteur puis le bail commun,
            // même si une libération signale une erreur.
            _dynarecRequested = false;
        }
        _portableFrontend = null;
        _nativeDisposed = true;
    }
}
