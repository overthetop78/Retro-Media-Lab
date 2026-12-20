using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct ErrorDefinition(
        ErrorCode Code, string Id, string LocalizationKey, string InvariantFormat);

    internal sealed class DynarecException : Exception, IDynarecDiagnostic
    {
        private readonly object?[] _arguments;
        private readonly IReadOnlyList<object?> _view;
        internal ErrorDefinition Definition { get; }
        internal ErrorCode Code => Definition.Code;
        public string DiagnosticId => Definition.Id;
        public string LocalizationKey => Definition.LocalizationKey;
        public IReadOnlyList<object?> Arguments => _view;

        internal DynarecException(ErrorDefinition definition, Exception? inner,
            params object?[] arguments)
            : base(string.Format(CultureInfo.InvariantCulture,
                definition.InvariantFormat, arguments), inner)
        {
            Definition = definition;
            _arguments = (object?[])arguments.Clone();
            _view = Array.AsReadOnly(_arguments);
        }
    }

    internal static class Errors
    {
        internal static DynarecException Create(ErrorCode code,
            params object?[] arguments)
            => new(ErrorCatalog.Get(code), null, arguments);

        internal static DynarecException Wrap(Exception error)
        {
            ArgumentNullException.ThrowIfNull(error);
            return error as DynarecException ??
                new DynarecException(ErrorCatalog.SystemFailure, error);
        }
    }
    internal sealed class FaultSink : IDisposable
    {
        private nint _handle;
        private Exception? _error;
        internal FaultSink() => _handle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        internal nint Address => _handle;
        internal void Capture(Exception error) => Interlocked.CompareExchange(ref _error, error, null);
        internal Exception? Take() => Interlocked.Exchange(ref _error, null);
        public void Dispose()
        {
            nint handle = Interlocked.Exchange(ref _handle, 0);
            if (handle != 0) GCHandle.FromIntPtr(handle).Free();
        }
    }

    // Called only from the catch of a typed managed helper. Never throw across
    // the unmanaged call boundary, including while recording the original error.
    internal static unsafe void ReportFault(NativeContext* context, Exception error)
    {
        if (context == null) return;
        try
        {
            if (context->FaultOwner != 0 &&
                GCHandle.FromIntPtr(context->FaultOwner).Target is FaultSink sink)
                sink.Capture(error);
        }
        catch { }
        finally { context->Reason = ExitReason.Fault; }
    }

}
