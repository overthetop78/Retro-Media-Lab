namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Tables;

internal static class M5881xVideoTables
{
    // Couleurs de présentation de la référence Python, dans l'ordre : terrain,
    // fond, balle/filet, score, buts, raquettes, débordements et murs.
    private static readonly uint[] VolleyballPalette =
        [0xff6d70f9, 0xff19b537, 0xffc7dbfd, 0xffedfd84, 0xff84686a,
         0xff408caf, 0xffa6e6ff, 0xff148fff, 0xff59ef71, 0xffcddcfb];
    private static readonly uint[] TennisPalette =
        [0xffc07645, 0xff0e7aab, 0xfffae7b4, 0xffcdf0ff, 0xff4cbd7c,
         0xffa36878, 0xffd0ecb2, 0xff13a6fe, 0xff53d2ff, 0xffdad2b0];
    private static readonly uint[] HockeyPalette =
        [0xff2cc94c, 0xff505068, 0xff98ff8d, 0xffaefbff, 0xff3a687f,
         0xff51bc29, 0xffff9fff, 0xff9c5980, 0xffa098ac, 0xff98ff8d];
    private static readonly uint[] PingPongPalette =
        [0xff707070, 0xff707070, 0xffdedede, 0xffaefb8f, 0xffdedede,
         0xffd0a1e8, 0xffd0a1e8, 0xffd0a1e8, 0xffdedede, 0xffdedede];
    private static readonly uint[] ShootingPalette =
        [0xff168787, 0xff168787, 0xffb7ffff, 0xffffb0dc, 0xffb7ffff,
         0xfff4dd58, 0xfff4dd58, 0xfff4dd58, 0xffb7ffff, 0xffb7ffff];

    internal static ReadOnlySpan<uint> Palette(int game) => game switch
    {
        0 => VolleyballPalette,
        1 => TennisPalette,
        2 or 4 => HockeyPalette,
        3 => TennisPalette,
        5 => VolleyballPalette,
        6 => PingPongPalette,
        7 => ShootingPalette,
        _ => throw new ArgumentOutOfRangeException(nameof(game))
    };

    // Chiffres fonctionnels 3 × 5 ; aucune police hôte n'est nécessaire.
    private static readonly ushort[] DigitPatterns =
        [0b111_101_101_101_111, 0b010_110_010_010_111,
         0b111_001_111_100_111, 0b111_001_111_001_111,
         0b101_101_111_001_001, 0b111_100_111_001_111,
         0b111_100_111_101_111, 0b111_001_001_001_001,
         0b111_101_111_101_111, 0b111_101_111_001_111];

    internal static ReadOnlySpan<ushort> Digits => DigitPatterns;
}
