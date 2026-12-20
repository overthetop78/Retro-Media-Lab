using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1Core : IDisposable
{
    private readonly object _portableGate = new();
    private Sh1PortableFrontend? _portableFrontend;
    private bool _portableExecuting;
    private bool _portableDisposePending;
    private bool _portableDisposed;
    public bool UseDynarec { get; set; }
    internal bool PortableDisposePending => _portableDisposePending;

    private void ExecuteSelected(Sh1Bus memory, uint cycles, ISerialDevice device)
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            bool parentExecuting = _portableExecuting;
            _portableExecuting = true;
            try
            {
                if (UseDynarec && !parentExecuting)
                {
                    _ = Dynarec.HostTarget.Current;
                    ExecutePortable(memory, cycles, isSh1: true);
                }
                else Sh1Interpreter.ExecuteSh1(State, memory, cycles);

                memory.Sh1!.RunOnchipCycles((int)cycles, device);
                WdtExec(cycles);
                State.Cycles = State.Cycles < cycles ? 0 : State.Cycles - cycles;
            }
            finally
            {
                _portableExecuting = parentExecuting;
                if (!parentExecuting && _portableDisposePending) ClosePortable();
            }
        }
    }
    private unsafe void ExecutePortable(Sh1Bus memory, uint cycles, bool isSh1)
    {
        Sh1State state = State;
        Sh1State.NativeScalarLayout layout = Sh1State.NativeScalarLayout.For(state);
        fixed (uint* anchor = &state.GBR)
        {
            state.JitStatePointer = (nint)((byte*)anchor + layout.MinimumRelativeOffset);
            try
            {
                (_portableFrontend ??= new Sh1PortableFrontend(this)).ExecuteBatch(memory, cycles, isSh1);
            }
            finally { state.JitStatePointer = 0; }
        }
    }
    public void ReleaseExecutionResources()
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            if (_portableExecuting)
                throw new InvalidOperationException(Sh1CompilationConstants.StateError);
            _portableFrontend?.Dispose();
            _portableFrontend = null;
        }
    }

    public void Dispose()
    {
        lock (_portableGate)
        {
            if (_portableDisposed) return;
            if (_portableExecuting)
            {
                _portableDisposePending = true;
                _portableFrontend?.RequestStop();
                return;
            }
            ClosePortable();
        }
    }
    private void ClosePortable()
    {
        _portableFrontend?.Dispose();
        _portableFrontend = null;
        _portableDisposePending = false;
        _portableDisposed = true;
    }
}
