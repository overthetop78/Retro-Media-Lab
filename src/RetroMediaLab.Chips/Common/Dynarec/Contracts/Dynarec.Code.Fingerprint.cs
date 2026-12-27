namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CodeFingerprint(ulong A, ulong B, ulong C, ulong D);
}
