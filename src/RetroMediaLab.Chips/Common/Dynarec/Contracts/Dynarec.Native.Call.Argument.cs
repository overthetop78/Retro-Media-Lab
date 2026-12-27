namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct NativeCallArgument(CallArgumentKind Kind,
        DataType Type, Value Value, int Offset = 0)
    {
        internal static NativeCallArgument From(Value value, DataType type)
            => new(CallArgumentKind.Value, type, value);
        internal static NativeCallArgument Context(HostAbi abi)
            => new(CallArgumentKind.Context, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None);
        internal static NativeCallArgument Buffer(HostAbi abi, int offset)
            => new(CallArgumentKind.SpillAddress, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None, offset);
    }
}
