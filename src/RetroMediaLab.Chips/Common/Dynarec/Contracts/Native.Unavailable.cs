namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum UnavailableReason : byte
    {
        UnsupportedAbi, ExecutableMemory, NativeLibrary, UnwindRegistration, CompilerBusy
    }
    internal sealed class UnavailableException(UnavailableReason reason, Exception? inner = null)
        : Exception(MappingErrors.Unavailable, inner)
    {
        internal UnavailableReason Reason { get; } = reason;
    }
}
