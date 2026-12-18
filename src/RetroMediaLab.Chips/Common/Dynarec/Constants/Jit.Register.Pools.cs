namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class RegisterPools
    {
        internal const int HardwareRegisterCount = 32;
        internal const int VectorScratchCount = 2;
        internal const int X86VectorCount = 8;
        internal const int X64VectorCount = 16;
        internal const int Arm64VectorCount = 32;
        internal const int MemoryHelperArguments = 3;

        internal static readonly int[] X86General =
        [
            (int)X86.Register.Ebx, (int)X86.Register.Ebp
        ];
        internal static readonly int[] X64General =
        [
            (int)X64.Register.Rbx, (int)X64.Register.Rsi, (int)X64.Register.Rdi,
            (int)X64.Register.R8, (int)X64.Register.R9, (int)X64.Register.R10,
            (int)X64.Register.R12, (int)X64.Register.R13
        ];
        internal static readonly int[] Arm64General =
        [
            (int)Arm64.Register.X9, (int)Arm64.Register.X10,
            (int)Arm64.Register.X11, (int)Arm64.Register.X12,
            (int)Arm64.Register.X13, (int)Arm64.Register.X14,
            (int)Arm64.Register.X15, (int)Arm64.Register.X19,
            (int)Arm64.Register.X20, (int)Arm64.Register.X21,
            (int)Arm64.Register.X22, (int)Arm64.Register.X23,
            (int)Arm64.Register.X24, (int)Arm64.Register.X25,
            (int)Arm64.Register.X26
        ];

        internal static int[] General(Native.Architecture architecture)
            => architecture switch
            {
                Native.Architecture.X86 => X86General,
                Native.Architecture.X64 => X64General,
                Native.Architecture.Arm64 => Arm64General,
                _ => throw new PlatformNotSupportedException(Native.AbiErrors.Platform)
            };

        internal static int[] Vectors(Native.Architecture architecture, int scratchCount = VectorScratchCount)
        {
            int count = architecture switch
            {
                Native.Architecture.X86 => X86VectorCount,
                Native.Architecture.X64 => X64VectorCount,
                Native.Architecture.Arm64 => Arm64VectorCount,
                _ => throw new PlatformNotSupportedException(Native.AbiErrors.Platform)
            };
            return Enumerable.Range(scratchCount, count - scratchCount).ToArray();
        }
        internal const int FmaScratchCount = 3;
        internal const int FmaThirdScratch = 2;
    }
}
