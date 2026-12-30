using SkiaSharp;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
/// <summary>Trace les contours LCD fixes dans un tampon réutilisé, sans image raster de segment.</summary>
internal sealed class GameAndWatchLcdDisplay : IDisposable
{
    private readonly Dictionary<string, List<(SKPath Path, uint Color)>> _shapes = new(StringComparer.Ordinal);
    private readonly IReadOnlyDictionary<string, string[]> _bindings;
    private readonly (SKPath Path, uint Color)[] _orderedShapes;
    private readonly SKPaint _paint = new() { Color = new SKColor(0xff262727), IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKBitmap _bitmap;
    private readonly SKCanvas _canvas;
    private readonly byte[] _pixels;
    private readonly uint _background;
    private byte[]? _preparedBackground;
    private string? _preparedBackgroundGroup;
    private bool _disposed;
    internal ReadOnlyMemory<byte> Video => _pixels;
    internal GameAndWatchLcdDisplay(IReadOnlyList<GameAndWatchLcdPath> paths, IReadOnlyDictionary<string, string[]> bindings,
        int width, int height, int nativeWidth, int nativeHeight, uint background, int outputOffsetX = 0, int outputOffsetY = 0)
    {
        _bindings = bindings; _orderedShapes = new (SKPath Path, uint Color)[paths.Count]; _background = background; _pixels = new byte[width * height * 4]; var initialized = false;
        try
        {
            for (var index = 0; index < paths.Count; index++)
            {
                var item = paths[index];
                if (!_shapes.TryGetValue(item.Name, out var group)) _shapes.Add(item.Name, group = []);
                var shape = (SKPath.ParseSvgPathData(item.Path) ?? throw new InvalidOperationException(item.Name), item.Color);
                group.Add(shape); _orderedShapes[index] = shape;
            }
            _bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            _canvas = new SKCanvas(_bitmap);
            if (outputOffsetX != 0 || outputOffsetY != 0) _canvas.Translate(outputOffsetX, outputOffsetY);
            _canvas.Scale((float)width / nativeWidth, (float)height / nativeHeight); initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }
    /// <summary>Prépare le décor imprimé fixe à la résolution de sortie, sans modifier ses contours.</summary>
    internal void PrepareBackground(string group)
    {
        if (_preparedBackground is not null) throw new InvalidOperationException("Le décor fixe est déjà préparé.");
        Begin(); Show(group);
        _preparedBackground = _bitmap.GetPixelSpan().ToArray();
        _preparedBackgroundGroup = group;
    }
    internal void Begin()
    {
        if (_preparedBackground is null) _canvas.Clear(new SKColor(_background));
        else _preparedBackground.AsSpan().CopyTo(_bitmap.GetPixelSpan());
    }
    internal void Show(string name, string? variant = null)
    {
        if (_preparedBackgroundGroup is not null && variant is null && name == _preparedBackgroundGroup) return;
        foreach (var segment in _bindings[variant is null ? name : name + ":" + variant])
            foreach (var shape in _shapes[segment])
            {
                _paint.Color = new SKColor(shape.Color);
                _canvas.DrawPath(shape.Path, _paint);
            }
    }
    /// <summary>Trace les segments déjà décodés par le jeu, dans l'ordre de ses tables.</summary>
    internal void Render(ReadOnlySpan<bool> visible)
    {
        if (visible.Length != _orderedShapes.Length) throw new ArgumentException(nameof(visible));
        Begin();
        var color = (uint)_paint.Color;
        for (var index = 0; index < visible.Length; index++)
        {
            if (!visible[index]) continue;
            var shape = _orderedShapes[index];
            if (color != shape.Color) { color = shape.Color; _paint.Color = new SKColor(color); }
            _canvas.DrawPath(shape.Path, _paint);
        }
        End();
    }
    internal void End() => _bitmap.GetPixelSpan().CopyTo(_pixels);
    public void Dispose()
    {
        if (_disposed) return; _disposed = true;
        try { _canvas?.Dispose(); }
        finally { try { _bitmap?.Dispose(); } finally { try { _paint.Dispose(); } finally { foreach (var group in _shapes.Values) foreach (var shape in group) shape.Path.Dispose(); } } }
    }
}
