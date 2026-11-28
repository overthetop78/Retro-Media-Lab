using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static class MapleSettings
{
    internal static Sh4Platform Platform => Sh4DreamcastRuntime.Platform;
    internal static (string Path, string GameId, string FileName) Content => Sh4DreamcastRuntime.Content;
    internal static InputSettings Input { get; } = new();
    internal static byte[] EepromDigest { get; } = new byte[16];
    internal static byte[] VmuDigest { get; } = new byte[16];
    internal static Func<(bool Slave, int DrivingSimSlave)>? ReadArcadeSettings { get; set; }
    internal static (bool Slave, int DrivingSimSlave) Naomi => ReadArcadeSettings?.Invoke() ?? default;

    internal sealed class InputSettings
    {
        internal DreamcastKeyboardLayout KeyboardLanguage { get; set; } = DreamcastKeyboardLayout.Us;
        internal bool LightGunGame { get; set; }
        internal bool KeyboardGame { get; set; }
        internal bool MouseGame { get; set; }
        internal bool FourPlayerGames { get; set; }
    }

    internal static bool ActAsServer { get; set; }
    internal static bool GgpoEnabled => Sh4Configuration.RollbackEnabled;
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

internal enum DreamcastKeyboardLayout
{
    Jp = 1,
    Us,
    Uk,
    Ge,
    Fr,
    It,
    Sp,
    Sw,
    Ch,
    Nl,
    Pt,
    Latam,
    FrCa,
    Ru,
    Cn,
    Ko
}
