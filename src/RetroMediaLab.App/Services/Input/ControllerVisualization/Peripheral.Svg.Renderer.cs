using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SkiaSharp;
using Svg.Skia;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgRenderer
{
    internal static Rect CalculateBounds(
        SKPicture picture,
        double width,
        double height)
    {
        var source = picture.CullRect;

        if (source.Width <= 0
            || source.Height <= 0
            || width <= 0
            || height <= 0)
        {
            return Rect.Empty;
        }

        var scale = Math.Min(
            width / source.Width,
            height / source.Height);

        var renderedWidth = source.Width * scale;
        var renderedHeight = source.Height * scale;

        return new Rect(
            (width - renderedWidth) / 2,
            (height - renderedHeight) / 2,
            renderedWidth,
            renderedHeight);
    }

    internal static BitmapSource? Render(
        SKSvg svg,
        int width,
        int height)
    {
        if (svg.Picture is not { } picture
            || width <= 0
            || height <= 0)
        {
            return null;
        }

        var bounds = CalculateBounds(
            picture,
            width,
            height);

        if (bounds.IsEmpty)
            return null;

        var info = new SKImageInfo(
            width,
            height,
            SKColorType.Bgra8888,
            SKAlphaType.Premul);

        using var bitmap = new SKBitmap(info);

        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Transparent);

            canvas.Translate(
                (float)bounds.X,
                (float)bounds.Y);

            canvas.Scale(
                (float)(bounds.Width
                    / picture.CullRect.Width),
                (float)(bounds.Height
                    / picture.CullRect.Height));

            canvas.Translate(
                -picture.CullRect.Left,
                -picture.CullRect.Top);

            canvas.DrawPicture(picture);
        }

        var image = BitmapSource.Create(
            width,
            height,
            StandardDpi,
            StandardDpi,
            PixelFormats.Pbgra32,
            null,
            bitmap.GetPixels(),
            bitmap.ByteCount,
            bitmap.RowBytes);

        image.Freeze();

        return image;
    }
}
