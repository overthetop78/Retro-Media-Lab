using System.IO;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe class PvrTextureImageCodec
{
    internal delegate void PngWriter(string context, void* data, int size);

    [ThreadStatic]
    private static bool _flipOnLoad;

    [ThreadStatic]
    private static bool _flipOnWrite;

    internal static void FlipVerticallyOnLoadThread(bool flip) => _flipOnLoad = flip;

    internal static void FlipVerticallyOnWrite(bool flip) => _flipOnWrite = flip;

    internal static void Free(byte* data) => NativeMemory.Free(data);

    internal static byte* LoadFromFile(Stream stream, ref int width, ref int height, out int channels, int requestedChannels)
    {
        channels = 0;
        if (requestedChannels != 4)
            throw new ArgumentOutOfRangeException(nameof(requestedChannels));

        using SKCodec? codec = SKCodec.Create(stream);
        if (codec is null)
            return null;
        SKImageInfo info = new(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        int rowBytes = checked(info.Width * 4);
        int size = checked(rowBytes * info.Height);
        byte* pixels = (byte*)NativeMemory.Alloc((nuint)size);
        bool transferred = false;
        try
        {
            if (codec.GetPixels(info, (nint)pixels) != SKCodecResult.Success)
                return null;

            if (_flipOnLoad)
            {
                byte[] temporary = new byte[rowBytes];
                for (int y = 0; y < info.Height / 2; y++)
                {
                    Span<byte> top = new(pixels + y * rowBytes, rowBytes);
                    Span<byte> bottom = new(pixels + (info.Height - y - 1) * rowBytes, rowBytes);
                    top.CopyTo(temporary);
                    bottom.CopyTo(top);
                    temporary.AsSpan().CopyTo(bottom);
                }
            }
            width = info.Width;
            height = info.Height;
            channels = codec.Info.AlphaType == SKAlphaType.Opaque ? 3 : 4;
            transferred = true;
            return pixels;
        }
        finally
        {
            if (!transferred)
                NativeMemory.Free(pixels);
        }
    }

    internal static void WritePng(string path, int width, int height, int channels, void* pixels, int stride) =>
        WritePngToFunction(WriteFile, path, width, height, channels, pixels, stride);

    internal static void WritePngToFunction(PngWriter writer, string context, int width, int height,
        int channels, void* pixels, int stride)
    {
        if (channels is not (3 or 4))
            throw new ArgumentOutOfRangeException(nameof(channels));

        int sourceRowBytes = checked(width * channels);
        if (stride == 0)
            stride = sourceRowBytes;

        using SKBitmap bitmap = new(new SKImageInfo(width, height, SKColorType.Rgba8888,
            channels == 4 ? SKAlphaType.Unpremul : SKAlphaType.Opaque));
        byte* target = (byte*)bitmap.GetPixels();
        int targetRowBytes = checked(width * 4);
        for (int y = 0; y < height; y++)
        {
            int sourceY = _flipOnWrite ? height - y - 1 : y;
            byte* source = (byte*)pixels + sourceY * stride;
            byte* destination = target + y * bitmap.RowBytes;
            if (channels == 4)
            {
                new ReadOnlySpan<byte>(source, targetRowBytes).CopyTo(new Span<byte>(destination, targetRowBytes));
                continue;
            }
            for (int x = 0; x < width; x++)
            {
                *destination++ = *source++;
                *destination++ = *source++;
                *destination++ = *source++;
                *destination++ = 255;
            }
        }

        using SKData? encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        if (encoded is null)
            return;
        ReadOnlySpan<byte> bytes = encoded.AsSpan();
        fixed (byte* data = bytes)
            writer(context, data, bytes.Length);
    }

    private static void WriteFile(string path, void* data, int size)
    {
        using FileStream stream = File.Create(path);
        stream.Write(new ReadOnlySpan<byte>(data, size));
    }
}
