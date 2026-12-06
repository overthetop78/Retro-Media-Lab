namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal static partial class X64
    {
        internal static Native.Abi Abi { get; } = new(Native.CallingConvention.WindowsX64, 8, 16, 8, 32, [1, 2, 8, 9], [0, 1, 2, 3], 0xf0f8UL, 0xffc0UL, 128);
    }
}
