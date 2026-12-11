namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastSettings
{
    public static SoundSettings Aica { get; } = new();
    public static ContentSettings Content { get; } = new();
    public static InputSettings Input { get; } = new();
    public static NetworkSettings Network { get; } = new();
    public static ArcadeSettings Naomi { get; } = new();
    public static bool RaHardcoreMode { get; set; }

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
        public bool FastForwardMode { get; set; }
    }

    public sealed class NetworkSettings
    {
        public bool Online { get; set; }
        public NetworkDigests Md5 { get; } = new();
    }

    public sealed class NetworkDigests
    {
        internal byte[] Game { get; } = new byte[16];
        public byte[] Bios { get; } = new byte[16];
        public byte[] SaveState { get; } = new byte[16];
        public byte[] NvMemory { get; } = new byte[16];
        public byte[] NvMemory2 { get; } = new byte[16];

        public void Clear()
        {
            Array.Clear(Game);
            Array.Clear(Bios);
            Array.Clear(SaveState);
            Array.Clear(NvMemory);
            Array.Clear(NvMemory2);
        }
    }

    public sealed class ArcadeSettings
    {
        public bool Multiboard { get; set; }
        public bool Slave { get; set; }
        public int DrivingSimSlave { get; set; }
    }
}
