namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CopyRequest(Value Source, Value Destination);
    internal readonly record struct PhysicalCopy(DataType Type, Value Constant,
        ValueLocation Source, ValueLocation Destination);
}
