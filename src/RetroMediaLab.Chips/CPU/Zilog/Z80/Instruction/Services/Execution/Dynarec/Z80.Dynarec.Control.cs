using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> : IDisposable where TBus : class, ICpuZ80Bus
{
    private PortableFrontend? _portableFrontend;
    private bool _portableEnabled;
    private bool _portableDisposed;
    private bool _portableDisposePending;
    private int _nativeBlockInstructionLimit = Z80InstructionCompilationConstants.DefaultBlockInstructions;

    /// <summary>Maximum guest instructions per native region; zero uses the same single-instruction path as one.</summary>
    public int NativeBlockInstructionLimit
    {
        get => _nativeBlockInstructionLimit;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            if (value == _nativeBlockInstructionLimit) return;
            ReleaseExecutionResources();
            _nativeBlockInstructionLimit = value;
        }
    }

    public bool UseDynarec
    {
        get => _portableEnabled;
        set
        {
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            _portableFrontend?.AssertCanDispose();
            if (value) _ = Dynarec.HostTarget.Current;
            _portableEnabled = value;
            AbandonPortable();
        }
    }

    public unsafe void RunNative(uint target)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
        _ = Dynarec.HostTarget.Current;
        if (_executionState.Registers.cycles >= target) return;
        fixed (CpuZ80ExecutionState* current = &_executionState)
        {
            var frontend = _portableFrontend ??= new PortableFrontend(this, (nint)current);
            frontend.Run(target, (nint)current);
        }
    }

    private void ResetPortable()
    {
        if (_portableFrontend?.IsRunning != true) AbandonPortable();
    }

    private void CompletePortableDisposal()
    {
        if (_portableDisposed) return;
        _portableFrontend?.AssertCanDispose();
        try { _portableFrontend?.Dispose(); }
        finally
        {
            _irqCallback = null;
            _daisy = null;
            AbandonPortable();
            _portableFrontend = null;
            _portableEnabled = false;
            _portableDisposePending = false;
            _portableDisposed = true;
        }
    }

    /// <summary>Releases native resources on their owner thread without resetting the CPU or its bus.</summary>
    public void ReleaseExecutionResources()
    {
        ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
        if (_portableFrontend is not { } frontend) return;
        frontend.AssertCanDispose();
        frontend.Dispose();
        _portableFrontend = null;
    }

    public void Dispose()
    {
        if (_portableDisposed || _portableDisposePending) return;
        if (_portableFrontend?.IsRunning == true)
        {
            _portableFrontend.RequestDisposal();
            return;
        }
        CompletePortableDisposal();
    }
}
