namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal static partial class X86
    {
        internal static Native.Abi Abi { get; } = new(Native.CallingConvention.WindowsX86Cdecl, 4, 4, 4, 0, [], [], 0xf8UL, 0x0UL, 0);

        internal static Native.Abi Stdcall { get; } = new(Native.CallingConvention.WindowsX86Stdcall, 4, 4, 4, 0, [], [], 0xf8UL, 0, 0, calleePopsArguments: true);
    }
}
