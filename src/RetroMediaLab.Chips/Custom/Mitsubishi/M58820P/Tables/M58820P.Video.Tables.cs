namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Tables;

internal static class M58820PVideoTables
{
    // Chiffres et silhouettes fonctionnels, sans police ni image embarquée.
    internal static ReadOnlySpan<ushort> Digits =>
        [0b111_101_101_101_111, 0b010_110_010_010_111,
         0b111_001_111_100_111, 0b111_001_111_001_111,
         0b101_101_111_001_001, 0b111_100_111_001_111,
         0b111_100_111_101_111, 0b111_001_001_001_001,
         0b111_101_111_101_111, 0b111_101_111_001_111];
    internal static ReadOnlySpan<byte> Car => [0b01010, 0b11111, 0b01010, 0b01110, 0b01110, 0b01010, 0b11111, 0b01010];
}
