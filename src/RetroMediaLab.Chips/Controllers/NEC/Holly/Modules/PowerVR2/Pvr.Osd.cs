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

    internal static (float X, float Y) GetCrosshairPosition(int playerNum)
    {
        var aim = HollyChip.GraphicsReadPointingPosition(playerNum);
        float x = aim.X;
        float y = aim.Y;
        float width = 640f;
        float height = 480f;
        if (HollyChip.GraphicsRotate90)
        {
            float previousY = y;
            y = 639f - x;
            x = previousY;
            (width, height) = (height, width);
        }
        float scale = height / PvrRuntime.DisplayHeight;
        y /= scale;
        scale /= HollyChip.GraphicsScreenStretching / 100f;
        x = x / scale + (PvrRuntime.DisplayWidth - width / scale) / 2f;
        return (x, y);
    }
}
