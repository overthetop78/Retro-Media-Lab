namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private enum AddressAnalysisState : byte
    {
        Unvisited = 0,
        Visiting = 1,
        Complete = 2
    }
}
