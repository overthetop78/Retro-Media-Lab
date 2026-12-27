namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct ValueLocation(int Register, int SpillOffset)
    {
        internal bool IsSpilled => Register == Limits.NoIndex;
    }

    internal readonly record struct SavedRegister(bool Vector, int Register, int Offset);
}
