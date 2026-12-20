namespace RetroMediaLab.Chips.Common.Multithreading;

public interface IExecutionParticipant
{
    // Signal a cooperative exit. Do not wait for the execution to finish here.
    void RequestExit();
}
