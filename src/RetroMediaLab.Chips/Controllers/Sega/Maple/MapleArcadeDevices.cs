namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal enum MapleArcadeAxisType
{
    Full,
    Half
}

internal readonly record struct MapleArcadeAxis(string? Name, int Axis, MapleArcadeAxisType Type, bool Inverted);

internal readonly record struct MapleArcadeButton(string? Name, uint Source, uint Target, uint P1Target, uint P2Target);

internal sealed record MapleArcadeInputProfile(MapleArcadeButton[] Buttons, MapleArcadeAxis[] Axes);

internal interface IMapleArcadeDevices
{
    MapleArcadeInputProfile? Inputs { get; }
    byte[]? DefaultEeprom { get; }
    void InsertCard(int player);
    void InitializeDerbyCards();
    void Print(byte value);
}

internal static class MapleArcadeDevices
{
    internal static IMapleArcadeDevices? Devices { get; set; }

    internal static IMapleArcadeDevices Require() =>
        Devices ?? throw new NotSupportedException(MapleSettings.Platform.System.ToString());
}
