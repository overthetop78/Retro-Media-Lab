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

public static class DreamcastSettings
{
    internal static Sh4Platform Platform => Sh4DreamcastRuntime.Platform;
    internal static DisplaySettings Display { get; } = new();
    public static SoundSettings Aica { get; } = new();
    public static ContentSettings Content { get; } = new();
    public static InputSettings Input { get; } = new();
    public static NetworkSettings Network { get; } = new();
    public static ArcadeSettings Naomi { get; } = new();
    public static bool RaHardcoreMode { get; set; }

    internal sealed class DisplaySettings
    {
        internal int Width { get; set; } = 640;
        internal int Height { get; set; } = 480;
        internal float PointScale { get; set; } = 1f;
        internal float RefreshRate { get; set; }
        internal float Dpi { get; set; } = 96f;
        internal float UiScale { get; set; } = 1f;
    }

    public sealed class SoundSettings
    {
        public bool MuteAudio { get; set; }
    }

    public sealed class ContentSettings
    {
        public string Path { get; set; } = string.Empty;
        public string GameId { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;

        public void Reset()
        {
            Path = string.Empty;
            GameId = string.Empty;
            FileName = string.Empty;
            Title = string.Empty;
        }
    }

    public sealed class InputSettings
    {
        internal DreamcastKeyboardLayout KeyboardLanguage { get; set; } = DreamcastKeyboardLayout.Us;
        public bool FastForwardMode { get; set; }
        internal bool LightGunGame { get; set; }
        internal bool KeyboardGame { get; set; }
        internal bool MouseGame { get; set; }
        internal bool FourPlayerGames { get; set; }
    }

    public sealed class NetworkSettings
    {
        public bool Online { get; set; }
        public bool GgpoEnabled { get; set; }
        public NetworkDigests Md5 { get; } = new();
        internal byte[] EepromDigest => Md5.Eeprom;
        internal byte[] VmuDigest => Md5.Vmu;
    }

    public sealed class NetworkDigests
    {
        internal byte[] Game { get; } = new byte[16];
        public byte[] Bios { get; } = new byte[16];
        public byte[] SaveState { get; } = new byte[16];
        public byte[] NvMemory { get; } = new byte[16];
        public byte[] NvMemory2 { get; } = new byte[16];
        internal byte[] Eeprom { get; } = new byte[16];
        internal byte[] Vmu { get; } = new byte[16];

        public void Clear()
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

    public sealed class ArcadeSettings
    {
        public bool Multiboard { get; set; }
        public bool Slave { get; set; }
        public int DrivingSimSlave { get; set; }
    }
}
