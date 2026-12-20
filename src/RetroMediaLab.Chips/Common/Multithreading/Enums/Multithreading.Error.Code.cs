namespace RetroMediaLab.Chips.Common.Multithreading;

internal enum MultithreadingErrorCode : byte
{
    Session = 1,
    ExclusiveReentry = 2,
    Registrations = 3,
    WorkerState = 4
}
