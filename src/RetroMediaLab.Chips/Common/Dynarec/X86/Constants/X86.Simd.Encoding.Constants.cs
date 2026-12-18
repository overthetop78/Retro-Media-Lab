namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal static class SimdEncoding
    {
        internal const int PrefixSingle = 0xf3;
        internal const int PrefixDouble = 0xf2;
        internal const int PrefixInteger = 0x66;
        internal const int Escape = InstructionEncoding.Escape;
        internal const int RegisterMode = 0xc0;
        internal const int RegisterMask = InstructionEncoding.RegisterMask;
        internal const int RegisterShift = 3;
        internal const int X86RegisterCount = 8;
        internal const int X64RegisterCount = 16;
        internal const int Load = 0x10;
        internal const int Store = 0x11;
        internal const int MoveAligned = 0x28;
        internal const int Add = 0x58;
        internal const int Subtract = 0x5c;
        internal const int Multiply = 0x59;
        internal const int Divide = 0x5e;
        internal const int Sqrt = 0x51;
        internal const int And = 0x54;
        internal const int Or = 0x56;
        internal const int Xor = 0x57;
        internal const int FromGeneral = 0x6e;
        internal const int ToGeneral = 0x7e;
        internal const int Environment = 0xae;
        internal const int LoadEnvironmentExtension = 2;
        internal const int StoreEnvironmentExtension = 3;
    }
}
