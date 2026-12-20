using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class ErrorCatalog
    {
        internal static readonly ErrorDefinition Target =
            new(ErrorCode.Target, "DYN0001", "Dynarec.Error.Target", "No native backend is available for this process ABI.");
        internal static readonly ErrorDefinition Layout =
            new(ErrorCode.Layout, "DYN0002", "Dynarec.Error.Layout", "Invalid native execution layout.");
        internal static readonly ErrorDefinition State =
            new(ErrorCode.State, "DYN0003", "Dynarec.Error.State", "Invalid guest state description.");
        internal static readonly ErrorDefinition Service =
            new(ErrorCode.Service, "DYN0004", "Dynarec.Error.Service", "Invalid native service contract.");
        internal static readonly ErrorDefinition Code =
            new(ErrorCode.Code, "DYN0005", "Dynarec.Error.Code", "Invalid compiled code or translation dependency.");
        internal static readonly ErrorDefinition Session =
            new(ErrorCode.Session, "DYN0006", "Dynarec.Error.Session", "The native session is active or belongs to another thread.");
        internal static readonly ErrorDefinition Capacity =
            new(ErrorCode.Capacity, "DYN0007", "Dynarec.Error.Capacity", "The native execution capacity is insufficient.");
        internal static readonly ErrorDefinition Graph =
            new(ErrorCode.Graph, "DYN0008", "Dynarec.Error.Graph", "Invalid intermediate representation.");
        internal static readonly ErrorDefinition Unwind =
            new(ErrorCode.Unwind, "DYN0010", "Dynarec.Error.Unwind", "Invalid native unwind information or registration.");
        internal static readonly ErrorDefinition SystemFailure =
            new(ErrorCode.SystemFailure, "DYN0009", "Dynarec.Error.SystemFailure", "A system error interrupted native execution.");

        internal static ErrorDefinition Get(ErrorCode code) => code switch
        {
            ErrorCode.Target => Target,
            ErrorCode.Layout => Layout,
            ErrorCode.State => State,
            ErrorCode.Service => Service,
            ErrorCode.Code => Code,
            ErrorCode.Session => Session,
            ErrorCode.Capacity => Capacity,
            ErrorCode.Graph => Graph,
            ErrorCode.SystemFailure => SystemFailure,
            ErrorCode.Unwind => Unwind,
            _ => throw new ArgumentOutOfRangeException(nameof(code))
        };
    }
}
