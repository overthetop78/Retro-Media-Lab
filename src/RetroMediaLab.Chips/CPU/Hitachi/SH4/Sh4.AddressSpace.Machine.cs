using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Dreamcast.Holly;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    internal Sh4AddressSpace()
    {
        RecompilerContext = new Sh4Context(0, this);
        Scheduler = new Sh4Scheduler(RecompilerContext);
        Interrupts = new Sh4Interrupts(RecompilerContext, Sh4DreamcastRuntime.Debugger);
        BusStateRegisters = new Sh4BusStateController(Platform);
        CacheRegisters = new Sh4CacheAndTlbController(RecompilerContext, this, Sh4DreamcastRuntime.ResetCodeCache,
            Configuration, InstructionCache, OperandCache);
        Mmu = new Sh4Mmu(RecompilerContext, this, Sh4DreamcastRuntime.Debugger);
        DmaRegisters = new Sh4DmaRegisters(this, Interrupts);
        InterruptRegisters = new Sh4InterruptControllerRegisters(Interrupts);
        TimerRegisters.Attach(RecompilerContext, Scheduler, Interrupts);
    }

    internal Sh4Platform Platform => Sh4DreamcastRuntime.Platform;
    internal Sh4Configuration Configuration => Sh4DreamcastRuntime.Configuration;
    internal Sh4Debugger Debugger => Sh4DreamcastRuntime.Debugger;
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
    internal Sh4SerialFifoRegisters SerialFifoRegisters { get; } = new();
    internal Sh4SerialCommunicationRegisters SerialRegisters { get; } = new();
    internal Sh4TimerRegisters TimerRegisters { get; } = new();
    internal Sh4UserBreakRegisters UserBreakRegisters { get; } = new();
    internal Sh4InstructionCache InstructionCache { get; } = new();
    internal Sh4OperandCache OperandCache { get; } = new();
    internal HollySystemBus SystemBus { get; } = new();

    internal Sh4OpcodeDescriptor[] OpcodeTable => Sh4OpcodeTable.OpcodeDescriptors;
    internal Action<Sh4Context, uint>[] InterpreterHandlers { get; } =
        Array.ConvertAll<Sh4OpcodeDescriptor, Action<Sh4Context, uint>>(Sh4OpcodeTable.OpcodeDescriptors, static descriptor =>
        {
            var handler = descriptor.InterpreterOpcode!;
            return (Sh4Context context, uint opcode) => handler(Sh4DreamcastRuntime.Interpreter, context, opcode);
        });

    internal void BindRecompilerContext()
    {
        var controlBlock = new Sh4RecompilerControlBlock(RecompilerControlBlock);
        RecompilerContext.BindNativeAddress((nuint)Unsafe.AsPointer(ref controlBlock.Context));
        Sh4Context.ExchangeActive(RecompilerContext);
    }

    internal void FlushMmuTable() => Mmu.FlushTable();

    internal void SetMmuState() => Mmu.SetState();
}
