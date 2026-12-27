using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceDefinition
    {
        private readonly DataType[] _parameters;
        internal int Id { get; }
        internal nint Address { get; }
        internal DataType? Result { get; }
        internal ReadOnlySpan<DataType> Parameters => _parameters;
        internal ServiceEffects Effects { get; }
        internal bool WithContext { get; }
        // Lifetime protects only the function's executable code/library.
        // Per-CPU owners are borrowed by NativeRuntime.Run, never retained by the shared image.
        internal SafeHandle? Lifetime { get; }

        internal ServiceDefinition(int id, nint address, DataType? result,
            ReadOnlySpan<DataType> parameters, ServiceEffects effects,
            bool withContext, SafeHandle? lifetime = null)
        {
            if (id < 0 || address == 0) throw Errors.Create(ErrorCode.Service);
            ArgumentNullException.ThrowIfNull(effects);
            if (result is { } type) Scalar(type);
            foreach (DataType parameter in parameters) Scalar(parameter);
            Id = id;
            Address = address;
            Result = result;
            _parameters = parameters.ToArray();
            Effects = effects;
            WithContext = withContext;
            Lifetime = lifetime;
        }

        private static void Scalar(DataType type)
        {
            if (type is not (DataType.I32 or DataType.I64 or DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Service);
        }
    }
}
