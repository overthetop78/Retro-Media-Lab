using System.Diagnostics;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private void CPUSwap(ref uint a, ref uint b)
    {
        uint c = b;
        b = a;
        a = c;
    }

    private void CPUSwitchMode(int mode, bool saveState)
    {
        CPUUpdateCPSR();

        switch (ArmMode)
        {
            case UserMode:
            case SystemMode:
                Reg[(int)R13_USR].I = Reg[StackPointerRegister].I;
                Reg[(int)R14_USR].I = Reg[(int)RN_LR].I;
                Reg[(int)RN_SPSR].I = Reg[(int)RN_CPSR].I;
                break;
            case FiqMode:
                CPUSwap(ref Reg[(int)R8_FIQ].I, ref Reg[8].I);
                CPUSwap(ref Reg[(int)R9_FIQ].I, ref Reg[9].I);
                CPUSwap(ref Reg[(int)R10_FIQ].I, ref Reg[10].I);
                CPUSwap(ref Reg[(int)R11_FIQ].I, ref Reg[11].I);
                CPUSwap(ref Reg[(int)R12_FIQ].I, ref Reg[12].I);
                Reg[(int)R13_FIQ].I = Reg[StackPointerRegister].I;
                Reg[(int)R14_FIQ].I = Reg[(int)RN_LR].I;
                Reg[(int)SPSR_FIQ].I = Reg[(int)RN_SPSR].I;
                break;
            case IrqMode:
                Reg[(int)R13_IRQ].I = Reg[StackPointerRegister].I;
                Reg[(int)R14_IRQ].I = Reg[(int)RN_LR].I;
                Reg[(int)SPSR_IRQ].I = Reg[(int)RN_SPSR].I;
                break;
            case SupervisorMode:
                Reg[(int)R13_SVC].I = Reg[StackPointerRegister].I;
                Reg[(int)R14_SVC].I = Reg[(int)RN_LR].I;
                Reg[(int)SPSR_SVC].I = Reg[(int)RN_SPSR].I;
                break;
            case AbortMode:
                Reg[(int)R13_ABT].I = Reg[StackPointerRegister].I;
                Reg[(int)R14_ABT].I = Reg[(int)RN_LR].I;
                Reg[(int)SPSR_ABT].I = Reg[(int)RN_SPSR].I;
                break;
            case UndefinedMode:
                Reg[(int)R13_UND].I = Reg[StackPointerRegister].I;
                Reg[(int)R14_UND].I = Reg[(int)RN_LR].I;
                Reg[(int)SPSR_UND].I = Reg[(int)RN_SPSR].I;
                break;
        }

        uint cpsr = Reg[(int)RN_CPSR].I;
        uint spsr = Reg[(int)RN_SPSR].I;

        switch (mode)
        {
            case UserMode:
            case SystemMode:
                Reg[StackPointerRegister].I = Reg[(int)R13_USR].I;
                Reg[(int)RN_LR].I = Reg[(int)R14_USR].I;
                break;
            case FiqMode:
                CPUSwap(ref Reg[8].I, ref Reg[(int)R8_FIQ].I);
                CPUSwap(ref Reg[9].I, ref Reg[(int)R9_FIQ].I);
                CPUSwap(ref Reg[10].I, ref Reg[(int)R10_FIQ].I);
                CPUSwap(ref Reg[11].I, ref Reg[(int)R11_FIQ].I);
                CPUSwap(ref Reg[12].I, ref Reg[(int)R12_FIQ].I);
                Reg[StackPointerRegister].I = Reg[(int)R13_FIQ].I;
                Reg[(int)RN_LR].I = Reg[(int)R14_FIQ].I;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_FIQ].I;
                break;
            case IrqMode:
                Reg[StackPointerRegister].I = Reg[(int)R13_IRQ].I;
                Reg[(int)RN_LR].I = Reg[(int)R14_IRQ].I;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_IRQ].I;
                break;
            case SupervisorMode:
                Reg[StackPointerRegister].I = Reg[(int)R13_SVC].I;
                Reg[(int)RN_LR].I = Reg[(int)R14_SVC].I;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_SVC].I;
                break;
            case AbortMode:
                Reg[StackPointerRegister].I = Reg[(int)R13_ABT].I;
                Reg[(int)RN_LR].I = Reg[(int)R14_ABT].I;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_ABT].I;
                break;
            case UndefinedMode:
                Reg[StackPointerRegister].I = Reg[(int)R13_UND].I;
                Reg[(int)RN_LR].I = Reg[(int)R14_UND].I;
                if (saveState)
                    Reg[(int)RN_SPSR].I = cpsr;
                else
                    Reg[(int)RN_SPSR].I = Reg[(int)SPSR_UND].I;
                break;
            default:
                Trace.TraceError(InvalidModeDiagnosticFormat, mode);
                Enabled = false;
                break;
        }
        Reg[(int)RN_CPSR].I = saveState ? cpsr : spsr;
        ArmMode = mode;
        CPUUpdateFlags();
        CPUUpdateCPSR();
    }

    internal void CPUUpdateCPSR()
    {
        Arm7RegisterPair cpsr = default;
        cpsr.I = Reg[(int)RN_CPSR].I & FiqDisableMask;
        cpsr.PSR.NZCV = Reg[(int)RN_PSR_FLAGS].FLG.NZCV;
        if (!ArmFiqEnable)
            cpsr.I |= FiqDisableMask;
        if (!ArmIrqEnable)
            cpsr.I |= IrqDisableMask;
        cpsr.PSR.M = (uint)ArmMode;
        Reg[(int)RN_CPSR].I = cpsr.I;
    }

    private void CPUUpdateFlags()
    {
        uint cpsr = Reg[(int)RN_CPSR].I;
        Reg[(int)RN_PSR_FLAGS].FLG.NZCV = Reg[(int)RN_CPSR].PSR.NZCV;
        ArmIrqEnable = (cpsr & IrqDisableMask) == 0;
        ArmFiqEnable = (cpsr & FiqDisableMask) == 0;
        UpdateInterruptController();
    }

    private void CPUSoftwareInterrupt()
    {
        uint pc = Reg[(int)R15_ARM_NEXT].I;
        CPUSwitchMode(SupervisorMode, true);
        Reg[(int)RN_LR].I = pc;
        ArmIrqEnable = false;
        ArmNextPC = SoftwareInterruptVector;
    }

    private void CPUUndefinedException()
    {
        Trace.TraceWarning(UndefinedInstructionDiagnostic);
        uint pc = Reg[(int)R15_ARM_NEXT].I;
        CPUSwitchMode(UndefinedMode, true);
        Reg[(int)RN_LR].I = pc;
        ArmIrqEnable = false;
        ArmNextPC = UndefinedInstructionVector;
    }

    internal void CPUFiq()
    {
        uint pc = Reg[(int)R15_ARM_NEXT].I + CompilationConstants.InstructionBytes;
        CPUSwitchMode(FiqMode, true);
        Reg[(int)RN_LR].I = pc;
        ArmIrqEnable = false;
        ArmFiqEnable = false;
        UpdateInterruptController();
        ArmNextPC = FiqVector;
    }

    internal void UpdateInterruptController()
    {
        Reg[(int)INTR_PEND].I = _aica.ArmMemory.ArmInterruptLatched && ArmFiqEnable ? 1u : 0u;
    }
}
