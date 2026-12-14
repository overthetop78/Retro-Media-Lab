namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{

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

}
