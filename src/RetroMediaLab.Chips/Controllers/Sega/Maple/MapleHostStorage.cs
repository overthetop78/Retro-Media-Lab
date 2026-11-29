namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static class MapleHostStorage
{
    private static Func<string>? _arcadePath;

    internal static void Configure(Func<string> arcadePath) => _arcadePath = arcadePath;

    internal static string GetArcadeFlashPath() =>
        (_arcadePath ?? throw new InvalidOperationException())();
}
