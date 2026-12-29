namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Tables;

internal static class M58821PTables
{
    internal static ReadOnlySpan<ushort> Digits => [0b111101101101111, 0b010110010010111,
        0b111001111100111, 0b111001111001111, 0b101101111001001,
        0b111100111001111, 0b111100111101111, 0b111001001001001,
        0b111101111101111, 0b111101111001111];
    internal static ReadOnlySpan<int> RowPoints => [8, 8, 4, 4, 2, 2];
    internal static ReadOnlySpan<int> LighterLeft => [5, 0, 1, 2, 3, 4];
    internal static ReadOnlySpan<int> LighterRight => [8, 13, 12, 11, 10, 9];
    internal static ReadOnlySpan<int> KillerLeft => [5, 4, 0, 1, 4, 5];
    internal static ReadOnlySpan<int> KillerRight => [8, 9, 13, 12, 9, 8];
}
