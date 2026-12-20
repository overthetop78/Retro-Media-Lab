namespace RetroMediaLab.Chips.Common.Multithreading;


internal static class MultithreadingErrorCatalog
{
    internal static readonly MultithreadingErrorDefinition Session = new(
        "MT0001", "Multithreading.Error.Session",
        "The execution session is active, closed, or owned by another thread.");

    internal static readonly MultithreadingErrorDefinition ExclusiveReentry = new(
        "MT0002", "Multithreading.Error.ExclusiveReentry",
        "An exclusive operation cannot wait for its own execution session.");

    internal static readonly MultithreadingErrorDefinition Registrations = new(
        "MT0003", "Multithreading.Error.Registrations",
        "The execution group still contains registrations or active operations.");

    internal static readonly MultithreadingErrorDefinition WorkerState = new(
        "MT0004", "Multithreading.Error.WorkerState",
        "The worker lifecycle or work request is invalid.");
}
