using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static partial class MapleDeviceHelper
{
    internal static partial uint GetAttachedDevices(uint bus)
    {
        Sh4HostRuntime.Verify(MapleInterface.Devices[bus, 5] is not null, "MapleDevices[bus][5] != nullptr");
        uint attached = 0;
        for (int port = 0; port < 5; port++)
        {
            MapleDevice? device = MapleInterface.Devices[bus, port];
            if (device is not null && device.LinkStatus())
                attached |= 1u << port;
        }
        return attached;
    }
}
