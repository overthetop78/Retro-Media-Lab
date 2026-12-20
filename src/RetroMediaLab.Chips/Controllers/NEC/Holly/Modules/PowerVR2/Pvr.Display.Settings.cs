namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed class PvrDisplaySettings
{
    internal int Width { get; set; } = 640;
    internal int Height { get; set; } = 480;
    internal float PointScale { get; set; } = 1f;
    internal float RefreshRate { get; set; }
    internal float Dpi { get; set; } = 96f;
    internal float UiScale { get; set; } = 1f;
}
