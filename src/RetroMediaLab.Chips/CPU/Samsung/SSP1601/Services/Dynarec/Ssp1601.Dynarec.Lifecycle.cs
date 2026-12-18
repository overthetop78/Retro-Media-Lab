using System.Runtime.InteropServices;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.CPU.Samsung.SSP1601;

public sealed partial class Ssp1601 : IDisposable
{
    private readonly object _executionGate = new();
    private PortableFrontend? _portable;
    private bool _executing;
    private bool _disposed;
    private bool _useDynarec;

    private int PortablePc
    {
        get => MemoryMarshal.Read<int>(_state.AsSpan(N.RawPcOffset, sizeof(int)));
        set => MemoryMarshal.Write(_state.AsSpan(N.RawPcOffset, sizeof(int)), in value);
    }

    public bool UseDynarec
    {
        get { lock (_executionGate) return _useDynarec; }
        set
        {
            lock (_executionGate)
            {
                EnsurePortableIdle();
                if (value && (!Native.Platform.IsSupported || _bus.ProgramCode.Length != N.ProgramBytes))
                    throw new PlatformNotSupportedException(N.StateError);
                _useDynarec = value;
            }
        }
    }

    private void EnsurePortableIdle()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_executing) throw new InvalidOperationException(N.StateError);
    }

    // La carte appelle ceci avant de modifier sa RAM programme, sous sa sérialisation machine.
    public void NotifyProgramWrite()
    {
        lock (_executionGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _portable?.InvalidateProgram();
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
