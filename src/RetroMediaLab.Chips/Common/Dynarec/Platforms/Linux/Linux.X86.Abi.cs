namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Linux
{
    internal static partial class X86
    {
        internal static Native.Abi Abi { get; } = new(Native.CallingConvention.LinuxX86Cdecl, 4, 16, 4, 0, [], [], 0xf8UL, 0x0UL, 0);
    }
}
