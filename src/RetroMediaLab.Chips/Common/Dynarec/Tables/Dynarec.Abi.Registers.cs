using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class AbiRegisters
    {
        internal static ReadOnlySpan<int> X86Values => [2];
        internal static ReadOnlySpan<int> X86Vectors => [2, 3, 4, 5, 6, 7];
        internal static ReadOnlySpan<int> Arm64Values
            => [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 19, 20, 21, 22];
        internal static ReadOnlySpan<int> Arm64Vectors
            => [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
                16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31];
        internal static ReadOnlySpan<int> X64Values => [2, 6, 7, 8, 9, 10, 11];
        internal static ReadOnlySpan<int> X64Vectors => [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> X86Saved => [3, 5, 6, 7];
        internal static ReadOnlySpan<int> WindowsX64Arguments => [1, 2, 8, 9];
        internal static ReadOnlySpan<int> SysVX64Arguments => [7, 6, 2, 1, 8, 9];
        internal static ReadOnlySpan<int> FirstFour => [0, 1, 2, 3];
        internal static ReadOnlySpan<int> FirstEight => [0, 1, 2, 3, 4, 5, 6, 7];
        internal static ReadOnlySpan<int> WindowsX64Saved => [3, 5, 6, 7, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> SysVX64Saved => [3, 5, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> WindowsX64Vectors => [6, 7, 8, 9, 10, 11, 12, 13, 14, 15];
        internal static ReadOnlySpan<int> Arm64Saved => [19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29];
        internal static ReadOnlySpan<int> Arm64SavedVectors => [8, 9, 10, 11, 12, 13, 14, 15];
    }
}
