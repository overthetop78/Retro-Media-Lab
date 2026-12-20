using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k : IDisposable
{
    private readonly object _portableGate = new();
    private PortableFrontend? _portableFrontend;
    private bool _portableExecuting;
    private bool _portableDisposePending;
    private bool _portableDisposed;
    internal bool UseDynarec { get; set; }

    internal int Execute(int cycles)
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            // Preserve the existing Running/Disabled/Faulted response on a
            // reentrant Execute without replacing the parent's native state.
            if (_portableExecuting) return ExecuteInterpreted(cycles);
            _portableExecuting = true;
            try
            {
                if (UseDynarec) _ = Dynarec.HostTarget.Current;
                return UseDynarec
                    ? ExecutePortable(cycles) : ExecuteInterpreted(cycles);
            }
            finally
            {
                _portableExecuting = false;
                if (_portableDisposePending) ClosePortable();
            }
        }
    }

    private unsafe int ExecutePortable(int cycles)
    {
        if ((_status & (Running | Disabled | Faulted)) != 0)
        {
            if (!JumpTable.IsValueCreated)
            {
                _ = JumpTable.Value;
                return 0;
            }
            return unchecked((int)(_status | 0x80000000u));
        }
        if (cycles <= 0) return -cycles;

        _jitExecutionPc = _pc;
        _jitExecutionCycles = cycles;
        _cycleToDo = cycles;
        try
        {
            CheckInterrupt(ref _jitExecutionPc, ref _jitExecutionCycles, ExceptionCycles);
            if ((_status & (Halted | Waiting)) != 0) return _cycleToDo;
            _cycleSup = 0;
            _status |= Running;
            NativeScalarLayout layout = NativeScalarLayout.For(this);
            fixed (uint* anchor = &_carry)
            {
                _jitStatePointer = (nint)((byte*)anchor + layout.MinimumRelativeOffset);
                try
                {
                    while (!_portableDisposePending)
                    {
                        _jitOpcode = Next(ref _jitExecutionPc, _jitExecutionCycles);
                        _jitPoint = (uint)C68kConstants.Point.Execute;
                        GetJitKey();
                        try
                        {
                            (_portableFrontend ??= new PortableFrontend(this)).ExecuteBody();
                        }
                        finally { _jitPoint = (uint)C68kConstants.Point.None; }
                        if (_portableDisposePending) break;
                        OpcodeExit exit = (OpcodeExit)_jitExit;
                        if (exit == OpcodeExit.Next) continue;
                        if (exit == OpcodeExit.ReallyEnd) break;
                        CheckInterrupt(ref _jitExecutionPc, ref _jitExecutionCycles, ExceptionCycles);
                        _jitExecutionCycles = unchecked(_jitExecutionCycles + _cycleSup);
                        if (_jitExecutionCycles <= 0) break;
                        _cycleSup = 0;
                    }
                }
                finally { _jitStatePointer = 0; }
            }
            return unchecked(_cycleToDo - _jitExecutionCycles);
        }
        finally
        {
            _status &= ~Running;
            _pc = _jitExecutionPc;
        }
    }

    internal void ReleaseExecutionResources()
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            if (_portableExecuting)
                throw new InvalidOperationException(C68kConstants.StateError);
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
