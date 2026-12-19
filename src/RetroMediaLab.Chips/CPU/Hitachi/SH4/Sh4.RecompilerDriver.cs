using System.Threading;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4RecompilerDriver : Sh4Interpreter
{
    private readonly object _portableGate = new();
    private readonly Sh4AddressSpace _addressSpace;
    private readonly Sh4BlockManager _blocks;
    private readonly Sh4Decoder _decoder;
    private readonly Sh4Cycles _portableColdCycles = new(N.NativeCycleRatio);
    private Sh4PortableFrontend? _portableFrontend;
    private int _portableOwner;
    private int _portableInvalidationPending;
    private bool _portableRunning;
    private bool _portableInitialized;
    private volatile bool _portableTerminationPending;

    internal static Sh4RecompilerDriver Current { get; private set; } = null!;
    internal Sh4AddressSpace AddressSpace => _addressSpace;
    internal Sh4BlockManager BlockManager => _blocks;
    internal Sh4Decoder Decoder => _decoder;
    internal const uint MainClock = 200_000_000;
    internal uint PortablePhysicalPC { get; private set; }

    internal Sh4RecompilerDriver()
        : base(Sh4DreamcastRuntime.AddressSpace, Sh4DreamcastRuntime.Debugger)
    {
        _addressSpace = Sh4DreamcastRuntime.AddressSpace;
        _blocks = new Sh4BlockManager(this, _addressSpace);
        _decoder = new Sh4Decoder(this);
        Current = this;
    }

    internal override void Initialize()
    {
        lock (_portableGate)
        {
            if (_portableRunning) throw new InvalidOperationException(N.StateError);
            ClosePortableResources();
            Current = this;
            bool complete = false;
            try
            {
                base.Initialize();
                _portableColdCycles.Initialize(Context);
                _blocks.Initialize();
                if (Native.Platform.IsSupported)
                    _portableFrontend = new Sh4PortableFrontend(this);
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
                throw new InvalidOperationException(N.StateError);
            _portableOwner = Environment.CurrentManagedThreadId;
            _portableRunning = true;
            Sh4Context? previous = null;
            bool exchanged = false;
            try
            {
                if (_portableFrontend is null)
                {
                    base.Run();
                    return;
                }
                previous = Sh4Context.ExchangeActive(Context);
                exchanged = true;
                Sh4Interpreter.Instance = this;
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
                        if (_portableColdFault) _portableColdCycles.AddCycles(N.ColdExceptionCycles);
                        else Context.CycleCounter += N.NativeExceptionRefund;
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
                    if (exchanged)
                    {
                        Sh4Interpreter.Instance = null;
                        Sh4Context.ExchangeActive(previous);
                    }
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
                    if (ReferenceEquals(Current, this)) Current = null!;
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

    internal override void Reset(bool hard)
    {
        lock (_portableGate)
        {
            if (_portableRunning) throw new InvalidOperationException(N.StateError);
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
        isRam = Sh4AddressSpace.TryGetDirectCodeView(physicalAddress, (uint)size, out nint direct);
        pointer = isRam ? (nuint)direct : 0;
        return true;
    }

    internal bool TryWriteMemoryImmediate(uint address, int size, ref nuint pointer, ref bool isRam,
        ref uint physicalAddress, Sh4RuntimeBlockInfo? block = null)
    {
        size = Math.Min(size, 4);
        if (!TranslateAddress(address, size, true, ref physicalAddress, block)) return false;
        isRam = Sh4AddressSpace.TryGetDirectCodeView(physicalAddress, (uint)size, out nint direct);
        pointer = isRam ? (nuint)direct : 0;
        return true;
    }

    internal void RaiseReadAddressError(uint pc) => Context.RaiseException(pc, Sh4ExceptionEvent.AddressErrorRead);
}

internal abstract partial class Sh4Executor
{
    internal static partial Sh4Executor GetSh4Recompiler() => new Sh4RecompilerDriver();
}
