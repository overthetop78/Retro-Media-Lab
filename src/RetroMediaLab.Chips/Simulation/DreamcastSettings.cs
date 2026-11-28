using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Dreamcast;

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

internal static class DreamcastSettings
{
    internal static Sh4Platform Platform => Sh4DreamcastRuntime.Platform;
    internal static DisplaySettings Display { get; } = new();
    internal static SoundSettings Aica { get; } = new();
    internal static ContentSettings Content { get; } = new();
    internal static InputSettings Input { get; } = new();
    internal static NetworkSettings Network { get; } = new();
    internal static ArcadeSettings Naomi { get; } = new();
    internal static bool RaHardcoreMode { get; set; }

    internal sealed class DisplaySettings
    {
        internal int Width { get; set; } = 640;
        internal int Height { get; set; } = 480;
        internal float PointScale { get; set; } = 1f;
        internal float RefreshRate { get; set; }
        internal float Dpi { get; set; } = 96f;
        internal float UiScale { get; set; } = 1f;
    }

    internal sealed class SoundSettings
    {
        internal bool MuteAudio { get; set; }
    }

    internal sealed class ContentSettings
    {
        internal string Path { get; set; } = string.Empty;
        internal string GameId { get; set; } = string.Empty;
        internal string FileName { get; set; } = string.Empty;
        internal string Title { get; set; } = string.Empty;

        internal void Reset()
        {
            Path = string.Empty;
            GameId = string.Empty;
            FileName = string.Empty;
            Title = string.Empty;
        }
    }

    internal sealed class InputSettings
    {
        internal DreamcastKeyboardLayout KeyboardLanguage { get; set; } = DreamcastKeyboardLayout.Us;
        internal bool FastForwardMode { get; set; }
        internal bool LightGunGame { get; set; }
        internal bool KeyboardGame { get; set; }
        internal bool MouseGame { get; set; }
        internal bool FourPlayerGames { get; set; }
    }

    internal sealed class NetworkSettings
    {
        internal bool Online { get; set; }
        internal bool GgpoEnabled { get; set; }
        internal NetworkDigests Md5 { get; } = new();
        internal byte[] EepromDigest => Md5.Eeprom;
        internal byte[] VmuDigest => Md5.Vmu;
    }

    internal sealed class NetworkDigests
    {
        internal byte[] Game { get; } = new byte[16];
        internal byte[] Bios { get; } = new byte[16];
        internal byte[] SaveState { get; } = new byte[16];
        internal byte[] NvMemory { get; } = new byte[16];
        internal byte[] NvMemory2 { get; } = new byte[16];
        internal byte[] Eeprom { get; } = new byte[16];
        internal byte[] Vmu { get; } = new byte[16];

        internal void Clear()
        {
            Array.Clear(Game);
            Array.Clear(Bios);
            Array.Clear(SaveState);
            Array.Clear(NvMemory);
            Array.Clear(NvMemory2);
            Array.Clear(Eeprom);
            Array.Clear(Vmu);
        }
    }

    internal sealed class ArcadeSettings
    {
        internal bool Multiboard { get; set; }
        internal bool Slave { get; set; }
        internal int DrivingSimSlave { get; set; }
    }
}
