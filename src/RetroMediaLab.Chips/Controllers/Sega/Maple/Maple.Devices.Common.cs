using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static partial class MapleDevices
{
    internal const int PortCount = 4;

    internal static void LimitJoystickMagnitude(int magnitude, ref sbyte x, ref sbyte y)
    {
        float length = (float)x * x + (float)y * y;
        if (length > (float)magnitude * magnitude)
        {
            length = MathF.Sqrt(length) / magnitude;
            x = unchecked((sbyte)MathF.Round(x / length, MidpointRounding.AwayFromZero));
            y = unchecked((sbyte)MathF.Round(y / length, MidpointRounding.AwayFromZero));
        }
    }

    internal static uint Swap32(uint value) => BinaryPrimitives.ReverseEndianness(value);
}
