using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2Core : IDisposable
{
    private readonly object _portableGate = new();
    private Sh2PortableFrontend? _portableFrontend;
    private bool _portableExecuting;
    private bool _portableDisposePending;
    private bool _portableDisposed;
    public bool UseDynarec { get; set; }
    public uint LastExecutedClocks { get; private set; }
    public bool ExecutionStopped { get; private set; }
    /// <summary>Requests a return after the current complete instruction, including its delay slot.</summary>
    public void RequestExecutionExit() => State.RequestExecutionExit();

    internal bool PortableDisposePending => _portableDisposePending;

    private void ExecuteSelected(Sh2Bus memory, uint cycles, bool isSh1, ISerialDevice? device)
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            bool parentExecuting = _portableExecuting;
            if (!parentExecuting)
            {
                State.BeginExecution();
                LastExecutedClocks = 0;
                ExecutionStopped = false;
            }
            _portableExecuting = true;
            try
            {
                if (UseDynarec && !parentExecuting)
                {
                    _ = Dynarec.HostTarget.Current;
                    ExecutePortable(memory, cycles, isSh1);
                }
                else if (isSh1) Sh2Interpreter.ExecuteSh1(State, memory, cycles);
                else Sh2Interpreter.Execute(State, memory, cycles);

                ExecutionStopped = State.ExecutionExitRequested;
                uint elapsed = ExecutionStopped ? Math.Min(cycles, State.Cycles) : cycles;
                LastExecutedClocks = elapsed;
                if (isSh1)
                {
                    memory.Sh1!.RunOnchipCycles((int)elapsed, device!);
                    WdtExec(elapsed);
                }
                else memory.ExecuteSh2Peripherals(elapsed);
                State.Cycles = State.Cycles < elapsed ? 0 : State.Cycles - elapsed;
            }
            finally
            {
                _portableExecuting = parentExecuting;
                if (!parentExecuting)
                {
                    if (_portableDisposePending) ClosePortable();
                }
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
    public void ReleaseExecutionResources()
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            if (_portableExecuting)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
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
