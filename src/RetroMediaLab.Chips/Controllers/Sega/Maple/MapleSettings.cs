using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static class MapleSettings
{
    internal static Sh4Platform Platform => DreamcastSettings.Platform;
    internal static DreamcastSettings.ContentSettings Content => DreamcastSettings.Content;
    internal static DreamcastSettings.InputSettings Input => DreamcastSettings.Input;
    internal static DreamcastSettings.NetworkSettings Network => DreamcastSettings.Network;
    internal static DreamcastSettings.ArcadeSettings Naomi => DreamcastSettings.Naomi;

    internal static bool ActAsServer { get; set; }
    internal static bool GgpoEnabled { get => Network.GgpoEnabled; set => Network.GgpoEnabled = value; }
    internal static int MultiboardSlaves { get; set; } = 1;
    internal static MapleDeviceType[] MainDevices { get; } = [SegaController, None, None, None];
    internal static MapleDeviceType[,] ExpansionDevices { get; } =
    {
        { SegaVmu, SegaVmu },
        { None, None },
        { None, None },
        { None, None }
    };
}
