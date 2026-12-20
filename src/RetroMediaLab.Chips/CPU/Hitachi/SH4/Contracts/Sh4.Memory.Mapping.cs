using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static partial class Sh4Machine
{
    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryMapping
    {
        public ulong StartAddress;
        public ulong EndAddress;
        public ulong MemoryOffset;
        public ulong MemorySize;

        [MarshalAs(UnmanagedType.U1)]
        public bool AllowWrites;
    }
}
