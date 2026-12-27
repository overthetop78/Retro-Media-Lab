using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static int Bytes(DataType type) => type switch
    {
        DataType.I8 => sizeof(byte),
        DataType.I16 => sizeof(ushort),
        DataType.I32 or DataType.F32 => sizeof(uint),
        DataType.I64 or DataType.F64 => sizeof(ulong),
        DataType.V128 => 2 * sizeof(ulong),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static bool BitcastTypes(DataType first, DataType second)
        => (first, second) is (DataType.I32, DataType.F32) or (DataType.F32, DataType.I32)
            or (DataType.I64, DataType.F64) or (DataType.F64, DataType.I64);
}
