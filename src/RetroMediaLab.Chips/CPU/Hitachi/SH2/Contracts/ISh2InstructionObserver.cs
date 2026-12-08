namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

public interface ISh2InstructionObserver
{
    bool InstructionObservationEnabled { get; }
    void BeforeInstruction(uint pc);
    void AfterInstruction(uint instructionPc, uint nextPc);
}
