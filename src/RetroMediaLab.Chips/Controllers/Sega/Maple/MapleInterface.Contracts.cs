global using MapleInterface = RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static unsafe partial class MapleInterface
{
    internal static partial void Init();
    internal static partial void Reset(bool hard);
    internal static partial void Term();
    internal static partial void ReconnectDevices();
    internal static partial void ReconnectDevice(int bus, int port);

    internal static partial void VBlank();
}
