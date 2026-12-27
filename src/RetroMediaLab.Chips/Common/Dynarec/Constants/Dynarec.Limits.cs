namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class Limits
    {
        internal const int NoIndex = -1;
        internal const int ExecutableMappingHandleToken = 1;
        internal const uint NativeCodeRevision = 5;
        internal const int GuidBytes = 16;
        internal const int FingerprintBytes = 32;
        internal const int AddressBits = 64;
        internal const int ByteBits = 8;
        internal const int DispatchIndexBits = 8;
        internal const int MaximumGuestPageShift = 30;
        internal const int CopyScratchBytes = 16;
        internal const int StorageAlignmentBytes = 16;
        internal const ulong VectorScratchMask = 0b11;
        internal const int DispatchEntries = 1 << DispatchIndexBits;
        internal const ulong DispatchMask = DispatchEntries - 1;
        internal const int StackAlignment = 16;
        internal const nuint StorageAlignment = StorageAlignmentBytes;
        internal const int Pointer32 = sizeof(uint);
        internal const int Pointer64 = sizeof(ulong);
        internal const int Pointer64Shift = 3;
        internal const int Pointer32Shift = 2;
        internal const int WindowsX64ShadowBytes = 32;
        internal const int X64PreservedVectorBytes = 16;
        internal const int Arm64PreservedVectorBytes = 8;
        internal const int X86StackRegister = 4;
        internal const int X86FrameRegister = 5;
        internal const int Arm64PlatformRegister = 18;
        internal const int Arm64FrameRegister = 29;
        internal const int Arm64LinkRegister = 30;
        internal const int Arm64StackRegister = 31;
        internal const int X86Context = 6, X86Spills = 7, X86State = 3, X86Budget = NoIndex;
        internal const int X64Context = 15, X64Spills = 14, X64State = 3;
        internal const int X64Budget = 12, X64Executed = 5, X64Memory = 13;
        internal const int Arm64Context = 28, Arm64Spills = 27, Arm64State = 26;
        internal const int Arm64Budget = 25, Arm64Executed = 23, Arm64Memory = 24;
    }
}
