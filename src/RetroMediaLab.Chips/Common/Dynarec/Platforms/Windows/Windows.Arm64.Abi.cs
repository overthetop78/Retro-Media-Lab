namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal static partial class Arm64
    {
        internal static Native.Abi Abi { get; } = new(Native.CallingConvention.WindowsArm64, 8, 16, 0, 0, [0, 1, 2, 3, 4, 5, 6, 7], [0, 1, 2, 3, 4, 5, 6, 7], 0xbff80000UL, 0xff00UL, 64, linkRegister: 30, reservedRegisters: 1UL << 18);
    }
}
