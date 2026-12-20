using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

internal sealed class MultithreadingException : InvalidOperationException, IMultithreadingDiagnostic
{
    private readonly MultithreadingErrorDefinition _definition;
    internal MultithreadingException(MultithreadingErrorDefinition definition)
        : base(definition.InvariantMessage) => _definition = definition;

    public string DiagnosticId => _definition.Id;
    public string LocalizationKey => _definition.LocalizationKey;
    public IReadOnlyList<object?> Arguments => Array.Empty<object?>();
}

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
