namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private enum BooleanKnowledge : sbyte
    {
        Unknown = 0,
        NonBoolean = -1,
        Boolean = 1
    }
}
