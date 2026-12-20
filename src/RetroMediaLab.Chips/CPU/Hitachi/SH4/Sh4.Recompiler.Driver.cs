using System.Threading;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4RecompilerDriver : Sh4Interpreter
{
    private readonly object _portableGate = new();
    private readonly Sh4AddressSpace _addressSpace;
    private readonly Sh4BlockManager _blocks;
    private readonly Sh4Decoder _decoder;
    private readonly Sh4Cycles _portableColdCycles = new(Sh4CompilationConstants.NativeCycleRatio);
    private Sh4PortableFrontend? _portableFrontend;
    private int _portableOwner;
    private int _portableInvalidationPending;
    private bool _portableRunning;
    private bool _portableInitialized;
    private volatile bool _portableTerminationPending;

    internal Sh4AddressSpace AddressSpace => _addressSpace;
    internal Sh4BlockManager BlockManager => _blocks;
    internal Sh4Decoder Decoder => _decoder;
    internal const uint MainClock = 200_000_000;
    internal uint PortablePhysicalPC { get; private set; }

    internal Sh4RecompilerDriver(Sh4AddressSpace addressSpace, Sh4Debugger debugger)
        : base(addressSpace, debugger)
    {
        ArgumentNullException.ThrowIfNull(addressSpace);
        ArgumentNullException.ThrowIfNull(debugger);
        _addressSpace = addressSpace;
        _blocks = new Sh4BlockManager(this, _addressSpace);
        _decoder = new Sh4Decoder(this);
        _addressSpace.Recompiler = this;
    }

    internal override void Initialize()
    {
        lock (_portableGate)
        {
            if (_portableRunning) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            ClosePortableResources();
            _addressSpace.Recompiler = this;
            bool complete = false;
            try
            {
                base.Initialize();
                _portableColdCycles.Initialize(Context);
                _blocks.Initialize();
                _ = Dynarec.HostTarget.Current;
                _portableTerminationPending = false;
                _portableInitialized = true;
                complete = true;
            }
            finally { if (!complete) ClosePortableResources(); }
        }
    }

    internal override void Run()
    {
        lock (_portableGate)
        {
            if (!_portableInitialized || _portableRunning)
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            _portableOwner = Environment.CurrentManagedThreadId;
            _portableRunning = true;
            try
            {
                _portableFrontend ??= new Sh4PortableFrontend(this);
                while (Context.CpuRunning && !_portableTerminationPending)
                {
                    try
                    {
                        if (Interlocked.Exchange(ref _portableInvalidationPending, 0) != 0)
                            _portableFrontend.Invalidate();
                        if (Context.CycleCounter <= 0)
                        {
                            Context.CycleCounter += Sh4Scheduler.TimeSlice;
                            UpdateSystemInterrupts();
                        }
                        if (!ResolvePortableEntry()) continue;
                        _portableFrontend.RunSlice();
                    }
                    catch (Sh4InstructionException exception)
                    {
                        _portableFrontend.AbandonPrepayment();
                        Context.RaiseException(exception.ProgramCounter, exception.Event);
                        if (_portableColdFault) _portableColdCycles.AddCycles(Sh4CompilationConstants.ColdExceptionCycles);
                        else Context.CycleCounter += Sh4CompilationConstants.NativeExceptionRefund;
                        _portableColdFault = false;
                    }
                }
            }
            catch (Sh4DebuggerStopException) { }
            finally
            {
                try
                {
                    Context.CpuRunning = false;
                }
                finally
                {
                    _portableRunning = false;
                    _portableOwner = 0;
                    if (_portableTerminationPending) ClosePortableResources();
                }
            }
        }
    }

    private void SignalPortableStop()
    {
        Sh4PortableFrontend? frontend = Volatile.Read(ref _portableFrontend);
        try { frontend?.RequestStop(); }
        catch (ObjectDisposedException) when (!ReferenceEquals(frontend, Volatile.Read(ref _portableFrontend))) { }
    }

    internal override void Stop()
    {
        if (_context is not null) base.Stop();
        SignalPortableStop();
    }

    internal override void Terminate()
    {
        _portableTerminationPending = true;
        Stop();
        lock (_portableGate)
        {
            if (_portableRunning) return; // Reentrant owner: the Run finally performs teardown.
            ClosePortableResources();
        }
    }

    private void ClosePortableResources()
    {
        Sh4PortableFrontend? frontend = Interlocked.Exchange(ref _portableFrontend, null);
        try { frontend?.Dispose(); }
        finally
        {
            try { _blocks.Terminate(); }
            finally
            {
                try { if (_context is not null) base.Terminate(); }
                finally
                {
                    _portableInitialized = false;
                    _portableTerminationPending = false;
                    if (ReferenceEquals(_addressSpace.Recompiler, this)) _addressSpace.Recompiler = null;
                }
            }
        }
    }

    internal override void ResetCache()
    {
        lock (_portableGate)
        {
            _portableFrontend?.Invalidate();
            _portableFrontend?.ReleaseCodePages(unmap: true);
            _blocks.Reset();
        }
    }

    internal override void ReleaseExecutionResources()
    {
        lock (_portableGate)
        {
            if (_portableRunning)
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            Sh4PortableFrontend? frontend = _portableFrontend;
            frontend?.Dispose();
            Volatile.Write(ref _portableFrontend, null);
        }
    }

    internal override void Reset(bool hard)
    {
        lock (_portableGate)
        {
            if (_portableRunning) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            ResetCache();
            base.Reset(hard);
            _portableColdCycles.Initialize(Context);
        }
    }

    internal void InvalidateFromMemory()
    {
        if (_portableOwner == Environment.CurrentManagedThreadId)
        {
            _portableFrontend?.Invalidate();
            return;
        }
        Interlocked.Exchange(ref _portableInvalidationPending, 1);
        SignalPortableStop();
    }

    private bool TranslateAddress(uint address, int size, bool write, ref uint outputAddress, Sh4RuntimeBlockInfo? block)
    {
        if (Mmu.Enabled && Mmu.IsTranslated(address, (uint)size))
        {
            if ((address & (uint)(size - 1)) != 0) return false;
            if (block is not null && (address >> 12) != (block.VirtualAddress >> 12)
                && (address >> 12) != ((block.VirtualAddress + block.GuestCodeSize - 1) >> 12)) return false;
            if (Mmu.TranslateData(address, write, out uint physical) != Sh4MmuError.None) return false;
            address = physical;
        }
        outputAddress = address;
        return true;
    }

    internal bool TryReadMemoryImmediate(uint address, int size, ref nuint pointer, ref bool isRam,
        ref uint physicalAddress, Sh4RuntimeBlockInfo? block = null)
    {
        size = Math.Min(size, 4);
        if (!TranslateAddress(address, size, false, ref physicalAddress, block)) return false;
        isRam = _addressSpace.TryGetDirectCodeView(physicalAddress, (uint)size, out nint direct);
        pointer = isRam ? (nuint)direct : 0;
        return true;
    }

    internal bool TryWriteMemoryImmediate(uint address, int size, ref nuint pointer, ref bool isRam,
        ref uint physicalAddress, Sh4RuntimeBlockInfo? block = null)
    {
        size = Math.Min(size, 4);
        if (!TranslateAddress(address, size, true, ref physicalAddress, block)) return false;
        isRam = _addressSpace.TryGetDirectCodeView(physicalAddress, (uint)size, out nint direct);
        pointer = isRam ? (nuint)direct : 0;
        return true;
    }

    internal void RaiseReadAddressError(uint pc) => Context.RaiseException(pc, Sh4ExceptionEvent.AddressErrorRead);
}

internal abstract partial class Sh4Executor
{
    internal static partial Sh4Executor GetSh4Recompiler(Sh4AddressSpace addressSpace, Sh4Debugger debugger) =>
        new Sh4RecompilerDriver(addressSpace, debugger);
}
