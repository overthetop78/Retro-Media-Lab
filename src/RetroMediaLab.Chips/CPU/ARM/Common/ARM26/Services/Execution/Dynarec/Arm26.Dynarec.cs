using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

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
        if (!_dynarecRequested || !Native.Platform.IsSupported)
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
