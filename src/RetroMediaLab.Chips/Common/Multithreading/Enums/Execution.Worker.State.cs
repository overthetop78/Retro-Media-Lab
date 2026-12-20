namespace RetroMediaLab.Chips.Common.Multithreading;

public enum ExecutionWorkerState : byte
{
    Created, Starting, Idle, Executing, Pausing, Paused,
    ExecutingCommand, Stopping, Stopped, Faulted, Disposed
}
