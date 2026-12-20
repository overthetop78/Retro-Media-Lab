using Xbrz;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe class PvrXbrz
{
    internal enum ColorFormat
    {
        Rgb,
        Argb
    }

    internal sealed class ScalerConfiguration
    {
        internal XbrzScaler.ScalerCfg Value { get; } = new();
    }

    internal static void Scale(int factor, uint* source, uint* destination, int width, int height,
        ColorFormat format, ScalerConfiguration configuration, int firstRow = 0, int lastRow = int.MaxValue)
    {
        firstRow = Math.Max(firstRow, 0);
        lastRow = Math.Min(lastRow, height);
        if (firstRow >= lastRow || width <= 0)
            return;

        if (factor == 1)
        {
            int offset = checked(firstRow * width);
            int length = checked((lastRow - firstRow) * width);
            new ReadOnlySpan<uint>(source + offset, length).CopyTo(new Span<uint>(destination + offset, length));
            return;
        }

        int sourceLength = checked(width * height);
        int targetWidth = checked(width * factor);
        int targetLength = checked(targetWidth * height * factor);
        int[] input = new ReadOnlySpan<int>((int*)source, sourceLength).ToArray();
        var output = new int[targetLength];
        var scaler = new XbrzScaler(factor, format == ColorFormat.Argb, configuration.Value);
        scaler.ScaleImage(input, output, width, height, firstRow, lastRow);

        int targetOffset = checked(firstRow * factor * targetWidth);
        int targetCount = checked((lastRow - firstRow) * factor * targetWidth);
        output.AsSpan(targetOffset, targetCount).CopyTo(new Span<int>((int*)destination + targetOffset, targetCount));
    }
}
