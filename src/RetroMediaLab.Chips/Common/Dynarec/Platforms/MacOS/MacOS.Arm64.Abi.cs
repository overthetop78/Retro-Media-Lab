namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class MacOS
{
    internal static partial class Arm64
    {
        internal static Native.Abi Abi { get; } = new(
            Native.CallingConvention.MacOSArm64,
            pointerBytes: 8, stackAlignment: 16, returnAddressBytes: 0, shadowBytes: 0,
            integerArguments: [0, 1, 2, 3, 4, 5, 6, 7],
            floatingArguments: [0, 1, 2, 3, 4, 5, 6, 7],
            preservedRegisters: 0xbff80000UL, preservedVectors: 0xff00UL,
            preservedVectorBits: 64, linkRegister: 30, reservedRegisters: 1UL << 18);
    }
}
