using Z80InstructionJitConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> : IDisposable where TBus : class, ICpuZ80Bus
{
    private PortableFrontend? _portableFrontend;
    private bool _portableEnabled;
    private bool _portableDisposed;
    private bool _portableDisposePending;

    public bool UseDynarec
    {
        get => _portableEnabled;
        set
        {
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            _portableFrontend?.AssertCanDispose();
            if (value && !Native.Platform.IsSupported)
                throw new PlatformNotSupportedException(Z80InstructionJitConstants.PlatformError);
            _portableEnabled = value;
            AbandonPortable();
        }
    }

    public void RunNative(uint target)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
        if (!Native.Platform.IsSupported) throw new PlatformNotSupportedException(Z80InstructionJitConstants.PlatformError);
        if (_state.cycles >= target) return;
        (_portableFrontend ??= new PortableFrontend(this)).Run(target);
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
            _state.irq_callback = null;
            _state.daisy = null;
            AbandonPortable();
            _portableFrontend = null;
            _portableWords = null;
            _portableEnabled = false;
            _portableDisposePending = false;
            _portableDisposed = true;
        }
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
