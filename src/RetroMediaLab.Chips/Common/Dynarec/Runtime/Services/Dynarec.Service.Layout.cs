using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceDefinition
    {
        internal DataType[] NativeArguments(HostAbi abi)
        {
            var types = new DataType[_parameters.Length + (WithContext ? 1 : 0)];
            int first = WithContext ? 1 : 0;
            if (WithContext)
                types[0] = abi.PointerBytes == sizeof(long) ? DataType.I64 : DataType.I32;
            _parameters.CopyTo(types, first);
            return types;
        }
    }

    internal sealed partial class ServiceSet
    {
        internal int MaximumArgumentCount()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int maximum = 0;
                foreach (ServiceDefinition definition in _definitions)
                    maximum = Math.Max(maximum, checked(definition.Parameters.Length +
                        (definition.WithContext ? 1 : 0)));
                return maximum;
            }
        }

        internal bool UsesRuntimeTiming
        {
            get
            {
                foreach (ServiceDefinition definition in _definitions)
                    if (definition.Effects.Timing != TimingEffects.None) return true;
                return false;
            }
        }

        internal int MaximumOutgoingBytes(HostAbi abi)
        {
            ArgumentNullException.ThrowIfNull(abi);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int maximum = abi.ShadowBytes;
                foreach (ServiceDefinition definition in _definitions)
                    foreach (ArgumentLocation argument in abi.Layout(definition.NativeArguments(abi)))
                        if (argument.Register < 0)
                            maximum = Math.Max(maximum, checked(argument.StackOffset -
                                abi.ReturnAddressBytes + argument.Bytes));
                return HostAbi.Align(maximum, Limits.StackAlignment);
            }
        }
    }
}
