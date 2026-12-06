namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Linux
{
    internal static partial class X64
    {
        internal static Native.Abi Abi { get; } = new(Native.CallingConvention.LinuxX64SystemV, 8, 16, 8, 0, [7, 6, 2, 1, 8, 9], [0, 1, 2, 3, 4, 5, 6, 7], 0xf038UL, 0x0UL, 0);
    }
}
