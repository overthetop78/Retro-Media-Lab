using System.Diagnostics;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4RecompilerDriver
{
    private bool ResolvePortableEntry()
    {
        uint address = Context.ProgramCounter;
        if ((address & 1) != 0)
        {
#if !SH4_STRICT_MODE
            if (Mmu.Enabled && ResolveWindowsCeEntry(address))
                address = Context.ProgramCounter;
            else
#endif
            {
                RaiseReadAddressError(address);
                return false;
            }
        }
        if (!Mmu.Enabled)
        {
            PortablePhysicalPC = address;
            return true;
        }
        Sh4MmuError error = Mmu.TranslateInstruction(address, out uint physical);
        if (error != Sh4MmuError.None)
        {
            Mmu.RaiseInstructionException(address, error);
            return false;
        }
        PortablePhysicalPC = physical;
        return true;
    }

#if !SH4_STRICT_MODE
    private bool ResolveWindowsCeEntry(uint address)
    {
        switch (address)
        {
            case Sh4CompilationConstants.WindowsCeClock:
                Context.Registers[0] = unchecked((uint)(Scheduler.Now64() * Sh4CompilationConstants.MillisecondsPerSecond / MainClock));
                Context.ProgramCounter = Context.ProcedureRegister;
                Context.CycleCounter -= Sh4CompilationConstants.WindowsCeServiceCycles;
                return true;
            case Sh4CompilationConstants.WindowsCeCounter:
            {
                nuint pointer = 0;
                bool direct = false;
                uint physical = 0;
                if (TryWriteMemoryImmediate(Context.Registers[4], sizeof(ulong), ref pointer, ref direct, ref physical) && direct)
                {
                    _blocks.PrepareManagedWrite(pointer, sizeof(ulong));
                    *(ulong*)pointer = Scheduler.Now64() >> Sh4CompilationConstants.WindowsCeCounterShift;
                    Context.Registers[0] = 1;
                    Context.ProgramCounter = Context.ProcedureRegister;
                    Context.CycleCounter -= Sh4CompilationConstants.WindowsCeServiceCycles;
                }
                else RaiseReadAddressError(address);
                return true;
            }
            case Sh4CompilationConstants.WindowsCeGetProcedure:
                if (IsDricasAuthenticationFunction(Context.Registers[5]))
                {
                    Trace.TraceInformation(Sh4CompilationConstants.AuthIntercepted);
                    Context.Registers[0] = Sh4CompilationConstants.WindowsCeAuthentication;
                    Context.ProgramCounter = Context.ProcedureRegister;
                }
                else RaiseReadAddressError(address);
                return true;
            case Sh4CompilationConstants.WindowsCeAuthentication:
                Debug.WriteLine(Sh4CompilationConstants.AuthCalled);
                Context.Registers[0] = 0;
                Context.ProgramCounter = Context.ProcedureRegister;
                return true;
            default:
                return false;
        }
    }

    private bool IsDricasAuthenticationFunction(uint virtualAddress)
    {
        if ((virtualAddress & Sh4CompilationConstants.HighWordMask) == 0) return false;
        uint physical = 0;
        foreach (char expected in Sh4CompilationConstants.AuthFunction)
        {
            if (physical == 0 && Mmu.Lookup(virtualAddress, out physical) != Sh4MmuError.None)
                return false;
            ushort actual = _addressSpace.ReadMemory16WithoutMmu(physical);
            if (actual != expected) return false;
            if (actual == 0) return true;
            virtualAddress += sizeof(ushort);
            physical = (virtualAddress & Sh4CompilationConstants.PageOffsetMask) == 0 ? 0 : physical + sizeof(ushort);
        }
        return false;
    }
#endif
}
