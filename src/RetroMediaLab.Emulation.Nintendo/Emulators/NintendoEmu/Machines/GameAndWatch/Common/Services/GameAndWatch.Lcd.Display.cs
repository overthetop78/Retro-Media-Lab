using SkiaSharp;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
/// <summary>Trace les contours LCD fixes dans un tampon réutilisé, sans image raster de segment.</summary>
internal sealed class GameAndWatchLcdDisplay : IDisposable
{
    private readonly Dictionary<string, List<(SKPath Path, uint Color)>> _shapes = new(StringComparer.Ordinal);
    private readonly IReadOnlyDictionary<string, string[]> _bindings;
    private readonly SKPaint _paint = new() { Color = new SKColor(0xff262727), IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKBitmap _bitmap;
    private readonly SKCanvas _canvas;
    private readonly byte[] _pixels;
    private readonly uint _background;
    private bool _disposed;
    internal ReadOnlyMemory<byte> Video => _pixels;
    internal GameAndWatchLcdDisplay(IReadOnlyList<GameAndWatchLcdPath> paths, IReadOnlyDictionary<string, string[]> bindings,
        int width, int height, int nativeWidth, int nativeHeight, uint background)
    {
        _bindings = bindings; _background = background; _pixels = new byte[width * height * 4]; var initialized = false;
        try
        {
            foreach (var item in paths)
            {
                if (!_shapes.TryGetValue(item.Name, out var group)) _shapes.Add(item.Name, group = []);
                group.Add((SKPath.ParseSvgPathData(item.Path) ?? throw new InvalidOperationException(item.Name), item.Color));
            }
            _bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            _canvas = new SKCanvas(_bitmap); _canvas.Scale((float)width / nativeWidth, (float)height / nativeHeight); initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }
    internal void Begin() => _canvas.Clear(new SKColor(_background));
    internal void Show(string name, string? variant = null)
    {
        foreach (var segment in _bindings[variant is null ? name : name + ":" + variant])
            foreach (var shape in _shapes[segment])
            {
                _paint.Color = new SKColor(shape.Color);
                _canvas.DrawPath(shape.Path, _paint);
            }
    }
    internal void End() => _bitmap.GetPixelSpan().CopyTo(_pixels);
    public void Dispose()
    {
        if (_disposed) return; _disposed = true;
        try { _canvas?.Dispose(); }
        finally { try { _bitmap?.Dispose(); } finally { try { _paint.Dispose(); } finally { foreach (var group in _shapes.Values) foreach (var shape in group) shape.Path.Dispose(); } } }
    }
}
