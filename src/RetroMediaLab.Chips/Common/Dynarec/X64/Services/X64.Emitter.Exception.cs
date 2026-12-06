namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal sealed class EmitterException(string message) : Exception(message)
    {
    }
}
