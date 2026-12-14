

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static class MapleDeviceHelper
{
    internal static uint GetAttachedDevices(IMapleBus bus, uint busId) => bus.GetAttachedDevices(busId);
}
