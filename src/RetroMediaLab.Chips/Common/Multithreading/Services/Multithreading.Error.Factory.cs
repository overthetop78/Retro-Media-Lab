using System;

namespace RetroMediaLab.Chips.Common.Multithreading;

internal static class MultithreadingErrors
{
    internal static MultithreadingException Create(MultithreadingErrorCode code)
        => new(code switch
        {
            MultithreadingErrorCode.Session => MultithreadingErrorCatalog.Session,
            MultithreadingErrorCode.ExclusiveReentry => MultithreadingErrorCatalog.ExclusiveReentry,
            MultithreadingErrorCode.Registrations => MultithreadingErrorCatalog.Registrations,
            MultithreadingErrorCode.WorkerState => MultithreadingErrorCatalog.WorkerState,
            _ => throw new ArgumentOutOfRangeException(nameof(code))
        });
}
