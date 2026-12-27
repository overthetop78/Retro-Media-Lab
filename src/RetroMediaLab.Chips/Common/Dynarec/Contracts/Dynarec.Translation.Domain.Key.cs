namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct TranslationDomainKey(ulong Mode, ulong Variant,
        ulong MemoryView, uint Continuation)
    {
        internal static TranslationDomainKey From(TranslationLocation location)
            => new(location.Mode, location.Variant, location.MemoryView, location.Continuation);
    }
}
