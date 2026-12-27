using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class UnwindTables
    {
        internal static ReadOnlySpan<byte> CieAugmentation => [(byte)'z', (byte)'R', 0];
        internal static ReadOnlySpan<int> X64DwarfRegisters => [0, 2, 1, 3, 7, 6, 4, 5, 8, 9, 10, 11, 12, 13, 14, 15];
    }
}
