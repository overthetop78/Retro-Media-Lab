using RetroMediaLab.VideoPresentation.Windows.Constants.Rendering.Emulation;
using RetroMediaLab.Emulation;
using System.Runtime.InteropServices;
using System.Diagnostics.CodeAnalysis;

namespace RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;

internal static class EmulationVideoPixelFunctions
{
    internal static bool HasPixels([NotNullWhen(true)] VideoFrame? frame) =>
        frame is { Width: > 0, Height: > 0, Pitch: > 0 }
        && frame.Pitch >= (long)frame.Width * (frame.PixelFormat == EmulationPixelFormat.Xrgb8888
            ? EmulationVideoPixelConstants.BytesPerBgraPixel : EmulationVideoPixelConstants.BytesPerPackedPixel)
        && frame.Pixels.Length >= (long)frame.Pitch * frame.Height;

    internal static bool TryGetXrgbArray(VideoFrame frame, out ArraySegment<byte> pixels)
    {
        pixels = default;
        return frame.PixelFormat == EmulationPixelFormat.Xrgb8888
            && frame.Width > 0 && frame.Height > 0
            && frame.Pitch >= (long)frame.Width * EmulationVideoPixelConstants.BytesPerBgraPixel
            && frame.Pixels.Length >= (long)frame.Pitch * frame.Height
            && MemoryMarshal.TryGetArray(frame.Pixels, out pixels);
    }

    internal static byte[] ToBgra32(VideoFrame frame)
    {
        if (!HasPixels(frame)) throw new ArgumentException(null, nameof(frame));
        var pitch = checked(frame.Width * EmulationVideoPixelConstants.BytesPerBgraPixel);
        var source = frame.Pixels.Span;
        var destination = GC.AllocateUninitializedArray<byte>(checked(pitch * frame.Height));
        for (var y = 0; y < frame.Height; y++)
        {
            var sourceRow = source.Slice(checked(y * frame.Pitch), frame.Pitch);
            var destinationRow = destination.AsSpan(checked(y * pitch), pitch);
            if (frame.PixelFormat == EmulationPixelFormat.Xrgb8888)
            {
                sourceRow[..Math.Min(sourceRow.Length, pitch)].CopyTo(destinationRow);
                for (var x = 0; x < frame.Width; x++)
                    destinationRow[x * EmulationVideoPixelConstants.BytesPerBgraPixel + EmulationVideoPixelConstants.AlphaByteOffset] = EmulationVideoPixelConstants.OpaqueAlpha;
                continue;
            }
            for (var x = 0; x < frame.Width; x++)
            {
                var sourceOffset = x * EmulationVideoPixelConstants.BytesPerPackedPixel;
                var value = sourceRow[sourceOffset] | sourceRow[sourceOffset + EmulationVideoPixelConstants.SecondPackedByteOffset] << EmulationVideoPixelConstants.HighByteBitShift;
                var offset = x * EmulationVideoPixelConstants.BytesPerBgraPixel;
                destinationRow[offset + EmulationVideoPixelConstants.BlueByteOffset] = (byte)((value & EmulationVideoPixelConstants.FiveBitMask) * EmulationVideoPixelConstants.OpaqueAlpha / EmulationVideoPixelConstants.FiveBitMaximum);
                if (frame.PixelFormat == EmulationPixelFormat.Rgb1555)
                {
                    destinationRow[offset + EmulationVideoPixelConstants.GreenByteOffset] = (byte)(
                        ((value >> EmulationVideoPixelConstants.GreenBitShift) &
                         EmulationVideoPixelConstants.FiveBitMask) * EmulationVideoPixelConstants.OpaqueAlpha /
                        EmulationVideoPixelConstants.FiveBitMaximum);
                    destinationRow[offset + EmulationVideoPixelConstants.RedByteOffset] = (byte)(
                        ((value >> EmulationVideoPixelConstants.Rgb1555RedBitShift) &
                         EmulationVideoPixelConstants.FiveBitMask) * EmulationVideoPixelConstants.OpaqueAlpha /
                        EmulationVideoPixelConstants.FiveBitMaximum);
                }
                else
                {
                    destinationRow[offset + EmulationVideoPixelConstants.GreenByteOffset] = (byte)(
                        ((value >> EmulationVideoPixelConstants.GreenBitShift) &
                         EmulationVideoPixelConstants.SixBitMask) * EmulationVideoPixelConstants.OpaqueAlpha /
                        EmulationVideoPixelConstants.SixBitMaximum);
                    destinationRow[offset + EmulationVideoPixelConstants.RedByteOffset] = (byte)(
                        ((value >> EmulationVideoPixelConstants.Rgb565RedBitShift) &
                         EmulationVideoPixelConstants.FiveBitMask) * EmulationVideoPixelConstants.OpaqueAlpha /
                        EmulationVideoPixelConstants.FiveBitMaximum);
                }
                destinationRow[offset + EmulationVideoPixelConstants.AlphaByteOffset] = EmulationVideoPixelConstants.OpaqueAlpha;
            }
        }
        return destination;
    }
}
