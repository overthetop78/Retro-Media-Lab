namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private static ushort ComputeChecksum(ReadOnlySpan<byte> payload)
    {
        int sum = 0;
        foreach (byte value in payload)
            sum += value;
        return unchecked((ushort)-sum);
    }
}
