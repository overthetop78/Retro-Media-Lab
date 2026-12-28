using System.Threading;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601 : IDisposable
{
    private readonly object _executionGate = new();
    private PortableFrontend? _portable;
    private bool _executing;
    private bool _disposed;
    private bool _useDynarec;
    private int _stopRequested;

    public void RequestExecutionStop() => Volatile.Write(ref _stopRequested, 1);

    private int PortablePc
    {
        get => MemoryMarshal.Read<int>(_state.AsSpan(SspConstants.RawPcOffset, sizeof(int)));
        set => MemoryMarshal.Write(_state.AsSpan(SspConstants.RawPcOffset, sizeof(int)), in value);
    }

    public bool UseDynarec
    {
        get { lock (_executionGate) return _useDynarec; }
        set
        {
            lock (_executionGate)
            {
                EnsurePortableIdle();
                if (value)
                {
                    _ = Dynarec.HostTarget.Current;
                    if (_bus.ProgramCode.Length != SspConstants.ProgramBytes)
                        throw new PlatformNotSupportedException(SspConstants.StateError);
                }
                _useDynarec = value;
            }
        }
    }

    private void EnsurePortableIdle()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_executing) throw new InvalidOperationException(SspConstants.StateError);
    }

    // Called from the processor's external port while Run owns the gate.
    // Previously compiled code also survives a switch to the interpreter.
    internal void NotifyProgramWordWrite(ushort word, ushort value)
    {
        if (_portable is not null && _bus.ReadProgramWord(word) != value)
            _portable.InvalidateProgram(word);
    }

    internal void NotifyProgramWrite()
    {
        lock (_executionGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _portable?.InvalidateProgram();
        }
    }

    internal void ReleaseExecutionResources()
    {
        lock (_executionGate)
        {
            EnsurePortableIdle();
            _portable?.Dispose();
            _portable = null;
        }
    }

    public void Dispose()
    {
        lock (_executionGate)
        {
            if (_disposed) return;
            EnsurePortableIdle();
            _disposed = true;
            PortableFrontend? frontend = _portable;
            _portable = null;
            try { frontend?.Dispose(); }
            finally { _useDynarec = false; }
        }
    }
}
