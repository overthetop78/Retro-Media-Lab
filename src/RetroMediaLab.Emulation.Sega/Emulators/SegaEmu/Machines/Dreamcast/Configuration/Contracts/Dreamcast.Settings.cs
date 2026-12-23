namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastSettings
{
    public ContentSettings Content { get; } = new();
    public InputSettings Input { get; } = new();
    public NetworkSettings Network { get; } = new();

    public sealed class ContentSettings
    {
        public string Path { get; set; } = string.Empty;
        public string GameId { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;

        public void Reset()
        {
            Path = string.Empty;
            GameId = string.Empty;
            FileName = string.Empty;
        }
    }

    public sealed class InputSettings
    {
        public bool FastForwardMode { get; set; }
    }

    public sealed class NetworkSettings
    {
        public bool Online { get; set; }
    }
}
