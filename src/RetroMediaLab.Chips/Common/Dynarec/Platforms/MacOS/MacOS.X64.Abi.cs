namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class MacOS
{
    internal static partial class X64
    {
        internal static Native.Abi Abi { get; } = new(
            Native.CallingConvention.MacOSX64SystemV,
            pointerBytes: 8, stackAlignment: 16, returnAddressBytes: 8, shadowBytes: 0,
            integerArguments: [7, 6, 2, 1, 8, 9],
            floatingArguments: [0, 1, 2, 3, 4, 5, 6, 7],
            preservedRegisters: 0xf038UL, preservedVectors: 0, preservedVectorBits: 0);
    }
}
