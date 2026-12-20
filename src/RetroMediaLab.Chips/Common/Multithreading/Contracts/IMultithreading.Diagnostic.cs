using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

public interface IMultithreadingDiagnostic
{
    string DiagnosticId { get; }
    string LocalizationKey { get; }
    IReadOnlyList<object?> Arguments { get; }
}
