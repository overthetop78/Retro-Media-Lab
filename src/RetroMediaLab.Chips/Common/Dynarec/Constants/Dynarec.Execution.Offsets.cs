using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class LocationOffsets
    {
        internal static readonly int Pc = Offset(nameof(TranslationLocation.Pc));
        internal static readonly int Mode = Offset(nameof(TranslationLocation.Mode));
        internal static readonly int Variant = Offset(nameof(TranslationLocation.Variant));
        internal static readonly int MemoryView = Offset(nameof(TranslationLocation.MemoryView));
        internal static readonly int Continuation = Offset(nameof(TranslationLocation.Continuation));
        private static int Offset(string field)
            => checked((int)Marshal.OffsetOf<TranslationLocation>(field));
    }

    private static class ContextOffsets
    {
        internal static readonly int State = Offset(nameof(NativeContext.State));
        internal static readonly int Memory = Offset(nameof(NativeContext.Memory));
        internal static readonly int Dispatch = Offset(nameof(NativeContext.Dispatch));
        internal static readonly int Spills = Offset(nameof(NativeContext.Spills));
        internal static readonly int ReturnAddress = Offset(nameof(NativeContext.ReturnAddress));
        internal static readonly int DispatchAddress = Offset(nameof(NativeContext.DispatchAddress));
        internal static readonly int Budget = Offset(nameof(NativeContext.Budget));
        internal static readonly int Executed = Offset(nameof(NativeContext.Executed));
        internal static readonly int Location = Offset(nameof(NativeContext.Location));
        internal static readonly int Pending = Offset(nameof(NativeContext.PendingFlags));
        internal static readonly int Reason = Offset(nameof(NativeContext.Reason));
        internal static readonly int ExitMap = Offset(nameof(NativeContext.ExitMap));
        internal static readonly int HostMxcsr = Offset(nameof(NativeContext.HostMxcsr));
        internal static readonly int GuestMxcsr = Offset(nameof(NativeContext.GuestMxcsr));
        internal static readonly int HostFpcr = Offset(nameof(NativeContext.HostFpcr));
        internal static readonly int HostFpsr = Offset(nameof(NativeContext.HostFpsr));
        internal static readonly int GuestFpcr = Offset(nameof(NativeContext.GuestFpcr));
        internal static readonly int GuestFpsr = Offset(nameof(NativeContext.GuestFpsr));

        private static int Offset(string name)
            => checked((int)Marshal.OffsetOf<NativeContext>(name));
    }
}
