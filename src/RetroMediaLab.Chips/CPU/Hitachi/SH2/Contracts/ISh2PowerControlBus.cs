namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

public interface ISh2PowerControlBus
{
    void EnterSleepInstruction();
    bool CanResumeExecution { get; }
}
