namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private const int UserMode = 0x10;
    private const int FiqMode = 0x11;
    private const int IrqMode = 0x12;
    private const int SupervisorMode = 0x13;
    private const int AbortMode = 0x17;
    private const int UndefinedMode = 0x1B;
    private const int SystemMode = 0x1F;
    private const int StackPointerRegister = 13;
    private const uint FiqDisableMask = 0x40;
    private const uint IrqDisableMask = 0x80;
    private const uint SoftwareInterruptVector = 0x08;
    private const uint UndefinedInstructionVector = 0x04;
    private const uint FiqVector = 0x1C;
    private const uint ResetStackPointer = 0x03007F00;
    private const uint ResetIrqStackPointer = 0x03007FA0;
    private const uint ResetSupervisorStackPointer = 0x03007FE0;
    private const int MemoryAccessCycles = 1;
    private const int MemoryLoadCycles = 3 + MemoryAccessCycles;
    private const int InterruptSynchronizationCycles = 50;
    private const string InvalidModeDiagnosticFormat = "ARM7DI.CPSR.M={0:x2}";
    private const string UndefinedInstructionDiagnostic = "ARM7DI.UndefinedInstruction";
    private const string ResetDiagnostic = "ARM7DI.Reset";
}
