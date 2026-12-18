using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal partial class Sh4Interpreter
{
    private protected uint ExecutePortableColdInstruction()
    {
        int before = Context.CycleCounter;
        ExecuteOpcode(ReadNextOpcode());
        return unchecked((uint)(before - Context.CycleCounter));
    }

    private void ExecuteOpcode(ushort opcode)
    {
        var descriptor = OpcodeTable[opcode];
        if (descriptor.IsFloatingPoint && Context.StatusRegister.Fd)
            throw new Sh4InstructionException(Context.ProgramCounter - 2, Sh4ExceptionEvent.FpuDisabled);
        descriptor.InterpreterOpcode!(this, Context, opcode);
        _cycles.ExecuteCycles(descriptor);
    }

    private ushort ReadNextOpcode()
    {
        uint address = Context.ProgramCounter;
        if ((address & 1) != 0 && !Mmu.Enabled)
            throw new Sh4InstructionException(address, Sh4ExceptionEvent.AddressErrorRead);

        Context.ProgramCounter = address + 2;
        return ReadInstruction16(address);
    }

    internal override void Run()
    {
        Sh4Context context = Context;
        Sh4Context? previousContext = Sh4Context.ExchangeActive(context);
        Instance = this;
        try
        {
            context.RestoreHostRoundingMode();
            ref Sh4ContextData data = ref context.Data;
            Sh4OpcodeDescriptor[] opcodes = OpcodeTable;
            do
            {
                try
                {
                    do
                    {
                        uint address = data.ProgramCounter;
                        if ((address & 1) != 0 && !Mmu.Enabled)
                            throw new Sh4InstructionException(address, Sh4ExceptionEvent.AddressErrorRead);

                        data.ProgramCounter = address + 2;
                        ushort opcode = _addressSpace.ReadGuestInstruction(address);
                        Sh4OpcodeDescriptor descriptor = opcodes[opcode];
                        if (descriptor.IsFloatingPoint && data.StatusRegister.Fd)
                            throw new Sh4InstructionException(data.ProgramCounter - 2, Sh4ExceptionEvent.FpuDisabled);

                        descriptor.InterpreterOpcode!(this, context, opcode);
                        data.CycleCounter -= _cycles.CountCycles(descriptor);
                    } while (data.CycleCounter > 0);
                    data.CycleCounter += Sh4Scheduler.TimeSlice;
                    UpdateSystemInterrupts();
                }
                catch (Sh4InstructionException exception)
                {
                    RaiseException(exception.ProgramCounter, exception.Event);
                    _cycles.AddCycles(5 * InterpreterCpuRatio);
                }
            } while (data.CpuRunning != 0);
        }
        catch (Sh4DebuggerStopException)
        {
        }
        finally
        {
            context.CpuRunning = false;
            Instance = null;
            Sh4Context.ExchangeActive(previousContext);
        }
    }

    internal override void Start() => Context.CpuRunning = true;

    internal override void Stop()
    {
        Context.CpuRunning = false;
        Context.CycleCounter = 0;
    }

    internal override void Step()
    {
        Sh4Context? previousContext = Sh4Context.ExchangeActive(Context);
        Instance = this;
        try
        {
            Context.RestoreHostRoundingMode();
            ExecuteOpcode(ReadNextOpcode());
        }
        catch (Sh4InstructionException exception)
        {
            RaiseException(exception.ProgramCounter, exception.Event);
            _cycles.AddCycles(5 * InterpreterCpuRatio);
        }
        catch (Sh4DebuggerStopException)
        {
        }
        finally
        {
            Instance = null;
            Sh4Context.ExchangeActive(previousContext);
        }
    }

    internal override void Reset(bool hard)
    {
        Context = _addressSpace.RecompilerContext;
        Sh4HostRuntime.Verify(!Context.CpuRunning);

        if (hard)
        {
            _cycles.Initialize(Context);
            _instructionCache.Initialize(Context, _addressSpace.CacheRegisters, _addressSpace, Mmu);
            _operandCache.Initialize(Context, _addressSpace.CacheRegisters, _addressSpace, Mmu);
            int scheduledNext = Context.SchedulerNext;
            Context.Clear();
            Context.SchedulerNext = scheduledNext;
        }

        Context.ProgramCounter = 0xA0000000;
        Context.Registers.Clear();
        Context.BankedRegisters.Clear();
        Context.Gbr = Context.Ssr = Context.Spc = Context.Sgr = Context.Dbr = Context.Vbr = 0;
        Context.Mac = Context.ProcedureRegister = Context.Fpul = 0;

        Context.StatusRegister.SetFull(0x700000F0);
        Context.OldStatusRegister.Status = Context.StatusRegister.Status;
        Context.UpdateStatusRegister();
        Context.Fpscr.Full = 0x00040001;
        Context.OldFpscr = Context.Fpscr;

        _instructionCache.Reset(hard);
        _operandCache.Reset(hard);
        _cycles.Reset();
        Context.CycleCounter = Sh4Scheduler.TimeSlice;
        Trace.TraceInformation("Sh4 Reset");
    }

    internal override bool IsCpuRunning => Context.CpuRunning;

    internal void ExecuteDelaySlot()
    {
        try
        {
            ushort opcode = ReadNextOpcode();
            ValidateDelaySlotOpcode(opcode);
            ExecuteOpcode(opcode);
        }
        catch (Sh4InstructionException exception)
        {
            exception.AdjustForDelaySlot();
            throw;
        }
        catch (Sh4DebuggerStopException)
        {
            Context.ProgramCounter -= 2;
            throw;
        }
    }

    private void ValidateDelaySlotOpcode(ushort opcode)
    {
        if (OpcodeTable[opcode].IsAlwaysIllegalInDelaySlot(opcode)
            || (!Context.StatusRegister.MD && Sh4OpcodeDescriptor.IsPrivilegedOpcode(opcode)))
            throw new Sh4InstructionException(Context.ProgramCounter - 2, Sh4ExceptionEvent.IllegalInstruction);
    }

    internal bool ExecuteReturnFromExceptionDelaySlot()
    {
        try
        {
            ushort opcode = ReadNextOpcode();
            Context.StatusRegister.SetFull(Context.Ssr);
            bool interruptPending = Context.UpdateStatusRegister();
            ValidateDelaySlotOpcode(opcode);
            ExecuteOpcode(opcode);
            return interruptPending;
        }
        catch (Sh4InstructionException exception)
        {
            exception.AdjustForDelaySlot();
            throw;
        }
        catch (Sh4DebuggerStopException)
        {
            Context.ProgramCounter -= 2;
            throw;
        }
    }

    internal int UpdateSystemInterrupts()
    {
        Context.SchedulerNext -= Sh4Scheduler.TimeSlice;
        if (Context.SchedulerNext < 0)
            Scheduler.Tick(Sh4Scheduler.TimeSlice);
        return Context.InterruptPending ? _interrupts.Update() : 0;
    }

    internal override void Initialize()
    {
        Context = _addressSpace.RecompilerContext;
        Context.Clear();
        _cycles.Initialize(Context);
        _instructionCache.Initialize(Context, _addressSpace.CacheRegisters, _addressSpace, Mmu);
        _operandCache.Initialize(Context, _addressSpace.CacheRegisters, _addressSpace, Mmu);
    }

    internal override void Terminate()
    {
        Stop();
        Trace.TraceInformation("Sh4 Term");
    }

    internal static Sh4Executor GetSh4Interpreter(Sh4AddressSpace addressSpace, Sh4Debugger debugger) =>
        new Sh4Interpreter(addressSpace, debugger);
}

internal abstract partial class Sh4Executor
{
    internal static partial Sh4Executor GetSh4Interpreter()
    {
        var interpreter = new Sh4Interpreter(Sh4DreamcastRuntime.AddressSpace, Sh4DreamcastRuntime.Debugger);
        Sh4Interpreter.Instance = interpreter;
        return interpreter;
    }

}
