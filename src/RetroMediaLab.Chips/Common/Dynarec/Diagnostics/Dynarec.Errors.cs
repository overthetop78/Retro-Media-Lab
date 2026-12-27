using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class Errors
    {
        private static ErrorDefinition GetDefinition(ErrorCode code) => code switch
        {
            ErrorCode.Target => ErrorCatalog.Target,
            ErrorCode.Layout => ErrorCatalog.Layout,
            ErrorCode.State => ErrorCatalog.State,
            ErrorCode.Service => ErrorCatalog.Service,
            ErrorCode.Code => ErrorCatalog.Code,
            ErrorCode.Session => ErrorCatalog.Session,
            ErrorCode.Capacity => ErrorCatalog.Capacity,
            ErrorCode.Graph => ErrorCatalog.Graph,
            ErrorCode.SystemFailure => ErrorCatalog.SystemFailure,
            ErrorCode.Unwind => ErrorCatalog.Unwind,
            _ => throw new ArgumentOutOfRangeException(nameof(code))
        };

        internal static DynarecException Create(ErrorCode code,
            params object?[] arguments)
            => new(GetDefinition(code), null, arguments);

        internal static DynarecException Wrap(Exception error)
        {
            ArgumentNullException.ThrowIfNull(error);
            return error as DynarecException ??
                new DynarecException(ErrorCatalog.SystemFailure, error);
        }
    }
}
