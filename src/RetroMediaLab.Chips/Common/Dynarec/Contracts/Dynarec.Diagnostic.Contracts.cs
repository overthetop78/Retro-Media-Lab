using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

public interface IDynarecDiagnostic
{
    string DiagnosticId { get; }
    string LocalizationKey { get; }
    IReadOnlyList<object?> Arguments { get; }
}
