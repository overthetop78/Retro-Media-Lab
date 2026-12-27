using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

internal sealed class MultithreadingException : InvalidOperationException, IMultithreadingDiagnostic
{
    private readonly MultithreadingErrorDefinition _definition;
    internal MultithreadingException(MultithreadingErrorDefinition definition)
        : base(definition.Id) => _definition = definition;

    public string DiagnosticId => _definition.Id;
    public string LocalizationKey => _definition.LocalizationKey;
    public IReadOnlyList<object?> Arguments => Array.Empty<object?>();
}
