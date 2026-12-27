namespace RetroMediaLab.Chips.Common.Multithreading;


internal static class MultithreadingErrorCatalog
{
    internal static readonly MultithreadingErrorDefinition Session = new(
        "MT0001", "Multithreading.Error.Session");

    internal static readonly MultithreadingErrorDefinition ExclusiveReentry = new(
        "MT0002", "Multithreading.Error.ExclusiveReentry");

    internal static readonly MultithreadingErrorDefinition Registrations = new(
        "MT0003", "Multithreading.Error.Registrations");

    internal static readonly MultithreadingErrorDefinition WorkerState = new(
        "MT0004", "Multithreading.Error.WorkerState");
}
