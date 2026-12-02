using RetroMediaLab.VideoPresentation.Windows.Constants.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing;

internal sealed partial class SoftwareEmulationVideoProcessingPipeline : IEmulationVideoProcessingPipeline
{
    private static float[] Resample(float[] source, int sourceWidth, int sourceHeight, int outputWidth, int outputHeight, EmulationVideoSampling sampling, float[]? destination = null)
    {
        if (sourceWidth == outputWidth && sourceHeight == outputHeight) return source;
        var output = destination ?? new float[checked(outputWidth * outputHeight * 3)];
        var scaleX = outputWidth / (float)sourceWidth;
        var scaleY = outputHeight / (float)sourceHeight;
        Parallel.For(0, outputHeight, y =>
        {
            var sourceY = (y + 0.5f) / scaleY - 0.5f;
            for (var x = 0; x < outputWidth; x++)
            {
                var sourceX = (x + 0.5f) / scaleX - 0.5f;
                if (sampling == EmulationVideoSampling.Xbr)
                {
                    FilterXbr.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.Xbrz)
                {
                    FilterXbrz.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.Hqx)
                {
                    FilterHqx.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.Hq2x)
                {
                    FilterHq2x.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.Hq3x)
                {
                    FilterHq3x.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.Hq4x)
                {
                    FilterHq4x.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.TwoXSai)
                {
                    FilterTwoXSai.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.SuperTwoXSai)
                {
                    FilterSuperTwoXSai.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.SuperEagle)
                {
                    FilterSuperEagle.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.EpxScale2x)
                {
                    FilterEpxScale2x.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }                if (sampling == EmulationVideoSampling.ScaleFx)
                {
                    FilterScaleFx.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.ScaleNx)
                {
                    FilterScaleNx.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, scaleX, scaleY, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                if (sampling == EmulationVideoSampling.Sabr)
                {
                    FilterSabr.Sample(source, sourceWidth, sourceHeight, sourceX + 0.5f, sourceY + 0.5f, output.AsSpan((y * outputWidth + x) * 3, 3));
                    continue;
                }
                for (var channel = 0; channel < 3; channel++)
                {
                    output[(y * outputWidth + x) * 3 + channel] = sampling switch
                    {
                        EmulationVideoSampling.Nearest =>
                            FilterNormal.Sample(source, sourceWidth, sourceHeight, sourceX, sourceY, channel),
                        EmulationVideoSampling.Bilinear =>
                            FilterBilinear.Sample(source, sourceWidth, sourceHeight, sourceX, sourceY, channel),
                        EmulationVideoSampling.SharpBilinear =>
                            FilterSharpBilinear.Sample(source, sourceWidth, sourceHeight, sourceX, sourceY, scaleX, scaleY, channel),
                        EmulationVideoSampling.Bicubic =>
                            FilterBicubic.Sample(source, sourceWidth, sourceHeight, sourceX, sourceY, channel),
                        EmulationVideoSampling.Jinc2 =>
                            FilterJinc2.Sample(source, sourceWidth, sourceHeight, sourceX, sourceY, channel),
                        EmulationVideoSampling.Lanczos =>
                            FilterLanczos.Sample(source, sourceWidth, sourceHeight, sourceX, sourceY, channel),                        _ => throw new ArgumentOutOfRangeException(nameof(sampling), sampling, null)
                    };
                }
            }
        });
        return output;
    }

    private static float[] ResampleForLcd(float[] source, int sourceWidth, int sourceHeight,
        int panelWidth, int panelHeight, int outputWidth, int outputHeight)
    {
        if (sourceWidth == panelWidth && sourceHeight == panelHeight &&
            panelWidth == outputWidth && panelHeight == outputHeight) return source;

        // Resolve the two nearest samples together so the simulated panel need not
        // allocate a full frame of its own when the viewport is smaller.
        static int Project(int pixel, int from, int to) => (int)((2L * pixel + 1) * to / (2L * from));
        var columns = new int[outputWidth];
        for (var x = 0; x < outputWidth; x++)
            columns[x] = Project(Project(x, outputWidth, panelWidth), panelWidth, sourceWidth) * 3;

        var output = new float[checked(outputWidth * outputHeight * 3)];
        Parallel.For(0, outputHeight, y =>
        {
            var sourceRow = Project(Project(y, outputHeight, panelHeight), panelHeight, sourceHeight) * sourceWidth * 3;
            var outputRow = y * outputWidth * 3;
            for (var x = 0; x < outputWidth; x++)
                source.AsSpan(sourceRow + columns[x], 3).CopyTo(output.AsSpan(outputRow + x * 3, 3));
        });
        return output;
    }

    private static float Lerp(float first, float second, float amount) => first + (second - first) * amount;

}
