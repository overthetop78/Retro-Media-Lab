namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    private static byte EncodeAxis(short value) => (byte)((value >> 8) + StickCenter);

    private static void WriteStick(Span<byte> response, short x, short y)
    {
        var stickX = (sbyte)(x >> 8);
        var stickY = (sbyte)(y >> 8);
        float magnitudeSquared = stickX * stickX + stickY * stickY;
        if (magnitudeSquared > StickCenter * StickCenter)
        {
            float scale = MathF.Sqrt(magnitudeSquared) / StickCenter;
            stickX = unchecked((sbyte)MathF.Round(stickX / scale, MidpointRounding.AwayFromZero));
            stickY = unchecked((sbyte)MathF.Round(stickY / scale, MidpointRounding.AwayFromZero));
        }

        response[0] = (byte)(stickX + StickCenter);
        response[1] = (byte)(stickY + StickCenter);
    }

    private static void RejectOppositeDirections(ref uint keys, uint directions)
    {
        if ((keys & directions) == 0)
            keys |= directions;
    }

}
