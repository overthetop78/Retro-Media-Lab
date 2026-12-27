namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class ErrorCatalog
    {
        internal static readonly ErrorDefinition Target =
            new(ErrorCode.Target, "DYN0001", "Dynarec.Error.Target");
        internal static readonly ErrorDefinition Layout =
            new(ErrorCode.Layout, "DYN0002", "Dynarec.Error.Layout");
        internal static readonly ErrorDefinition State =
            new(ErrorCode.State, "DYN0003", "Dynarec.Error.State");
        internal static readonly ErrorDefinition Service =
            new(ErrorCode.Service, "DYN0004", "Dynarec.Error.Service");
        internal static readonly ErrorDefinition Code =
            new(ErrorCode.Code, "DYN0005", "Dynarec.Error.Code");
        internal static readonly ErrorDefinition Session =
            new(ErrorCode.Session, "DYN0006", "Dynarec.Error.Session");
        internal static readonly ErrorDefinition Capacity =
            new(ErrorCode.Capacity, "DYN0007", "Dynarec.Error.Capacity");
        internal static readonly ErrorDefinition Graph =
            new(ErrorCode.Graph, "DYN0008", "Dynarec.Error.Graph");
        internal static readonly ErrorDefinition Unwind =
            new(ErrorCode.Unwind, "DYN0010", "Dynarec.Error.Unwind");
        internal static readonly ErrorDefinition SystemFailure =
            new(ErrorCode.SystemFailure, "DYN0009", "Dynarec.Error.SystemFailure");
    }
}
