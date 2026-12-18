using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public sealed partial class Sh2Core : IDisposable
{
    private readonly object _portableGate = new();
    private Sh2PortableFrontend? _portableFrontend;
    private bool _portableExecuting;
    private bool _portableDisposePending;
    private bool _portableDisposed;
    public bool UseDynarec { get; set; }
    internal bool PortableDisposePending => _portableDisposePending;

    private void ExecuteSelected(Sh2Bus memory, uint cycles, bool isSh1, ISerialDevice? device)
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            bool parentExecuting = _portableExecuting;
            _portableExecuting = true;
            try
            {
                if (UseDynarec && Native.Platform.IsSupported && !parentExecuting)
                    ExecutePortable(memory, cycles, isSh1);
                else if (isSh1) Sh2Interpreter.ExecuteSh1(State, memory, cycles);
                else Sh2Interpreter.Execute(State, memory, cycles);

                if (isSh1)
                {
                    memory.Sh1!.RunOnchipCycles((int)cycles, device!);
                    WdtExec(cycles);
                }
                else memory.ExecuteSh2Peripherals(cycles);
                State.Cycles = State.Cycles < cycles ? 0 : State.Cycles - cycles;
            }
            finally
            {
                _portableExecuting = parentExecuting;
                if (!parentExecuting && _portableDisposePending) ClosePortable();
            }
        }
    }
    private unsafe void ExecutePortable(Sh2Bus memory, uint cycles, bool isSh1)
    {
        Sh2State state = State;
        Sh2State.NativeScalarLayout layout = Sh2State.NativeScalarLayout.For(state);
        fixed (uint* anchor = &state.GBR)
        {
            state.JitStatePointer = (nint)((byte*)anchor + layout.MinimumRelativeOffset);
            try
            {
                (_portableFrontend ??= new Sh2PortableFrontend(this)).ExecuteBatch(memory, cycles, isSh1);
            }
            finally { state.JitStatePointer = 0; }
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
        try { _portableFrontend?.Dispose(); }
        finally
        {
            _portableFrontend = null;
            _portableDisposePending = false;
            _portableDisposed = true;
        }
    }
}
