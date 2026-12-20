using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrOsd
{
    private static readonly uint[] LightgunCrosshairData =
    [
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue,
        uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, uint.MaxValue, uint.MaxValue, 0, 0, 0, 0, 0, 0, 0,
    ];

    internal static ReadOnlySpan<uint> GetCrosshairTextureData() => LightgunCrosshairData;

    internal static (float X, float Y) GetCrosshairPosition(PvrGraphicsModule module, PvrDisplaySettings displaySettings, int playerNum)
    {
        var aim = module.ReadPointingPosition(playerNum);
        float x = aim.X;
        float y = aim.Y;
        float width = 640f;
        float height = 480f;
        if (module.Rotate90)
        {
            float previousY = y;
            y = 639f - x;
            x = previousY;
            (width, height) = (height, width);
        }
        float scale = height / displaySettings.Height;
        y /= scale;
        scale /= module.ScreenStretching / 100f;
        x = x / scale + (displaySettings.Width - width / scale) / 2f;
        return (x, y);
    }
}
