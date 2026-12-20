using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private Sh4FaultMemoryRegistry.Registration? _faultRegistration;
    internal Sh4AddressSpace(Sh4Configuration configuration, Sh4Platform platform,
        Sh4Debugger debugger, Action resetCodeCache)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(debugger);
        ArgumentNullException.ThrowIfNull(resetCodeCache);
        Configuration = configuration;
        Platform = platform;
        Debugger = debugger;
        VirtualMemory = new Sh4VirtualMemory(Platform.GetWritableDataPath);
        MemoryWatch = new Sh4MemoryWatch(this);
        RecompilerContext = new Sh4Context(0, this);
        Scheduler = new Sh4Scheduler(RecompilerContext);
        Interrupts = new Sh4Interrupts(RecompilerContext, Debugger);
        SerialFifoRegisters = new Sh4SerialFifoRegisters(this);
        SerialFifoPort = new Sh4SerialFifoPort(SerialFifoRegisters, Scheduler, Interrupts, Configuration);
        BusStateRegisters = new Sh4BusStateController(Platform);
        CacheRegisters = new Sh4CacheAndTlbController(RecompilerContext, this, resetCodeCache,
            Configuration, InstructionCache, OperandCache);
        Mmu = new Sh4Mmu(RecompilerContext, this, Debugger);
        DmaRegisters = new Sh4DmaRegisters(this, Interrupts);
        InterruptRegisters = new Sh4InterruptControllerRegisters(Interrupts);
        TimerRegisters.Attach(RecompilerContext, Scheduler, Interrupts);
    }

    internal Sh4Platform Platform { get; }
    internal Sh4Configuration Configuration { get; }
    internal Sh4Debugger Debugger { get; }
    internal Sh4VirtualMemory VirtualMemory { get; }
    internal Sh4RecompilerDriver? Recompiler { get; set; }
    internal Action<Sh4Context, uint> FirmwareTrap { get; set; } = null!;
    internal bool HandleRamWriteAccess(nuint pointer) => Recompiler?.BlockManager.RamWriteAccess(pointer) ?? false;
    internal Sh4MemoryWatch MemoryWatch { get; }
    internal Sh4Context RecompilerContext { get; }
    internal Sh4Scheduler Scheduler { get; }
    internal Sh4Interrupts Interrupts { get; }
    internal Sh4Mmu Mmu { get; }
    internal Sh4CacheAndTlbController CacheRegisters { get; }
    internal Sh4BusStateController BusStateRegisters { get; }
    internal Sh4ClockGeneratorRegisters ClockRegisters { get; } = new();
    internal Sh4DmaRegisters DmaRegisters { get; }
    internal Sh4InterruptControllerRegisters InterruptRegisters { get; }
    internal Sh4RealTimeClockRegisters RealTimeClockRegisters { get; } = new();

    internal Sh4TimerRegisters TimerRegisters { get; } = new();
    internal Sh4UserBreakRegisters UserBreakRegisters { get; } = new();

    internal ISh4MemoryMap ExternalMemoryMap { get; set; } = null!;

    internal Sh4OpcodeDescriptor[] OpcodeTable => Sh4OpcodeTable.OpcodeDescriptors;

    internal void BindRecompilerContext()
    {
        var controlBlock = new Sh4RecompilerControlBlock(RecompilerControlBlock);
        RecompilerContext.BindNativeAddress((nuint)Unsafe.AsPointer(ref controlBlock.Context));
        _faultRegistration ??= Sh4FaultMemoryRegistry.Register(this);
    }

    internal void UnbindRecompilerContext()
    {
        _faultRegistration?.Dispose();
        _faultRegistration = null;
        RecompilerContext.BindNativeAddress(0);
    }

    internal void FlushMmuTable() => Mmu.FlushTable();

    internal void SetMmuState() => Mmu.SetState();
}
