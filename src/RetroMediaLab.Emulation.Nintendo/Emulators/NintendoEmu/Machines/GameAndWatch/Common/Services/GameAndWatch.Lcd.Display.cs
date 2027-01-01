using System.Runtime.InteropServices;
using SkiaSharp;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
/// <summary>Prépare les contours LCD fixes et compose les segments visibles dans un tampon réutilisé.</summary>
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
    private readonly record struct LcdSpan(int Offset, byte[] Pixels);
    private Dictionary<SKPath, LcdSpan[]>? _lcdCache;
    private Dictionary<string, LcdSpan[]>? _coloredLcdCache;
    private bool _disposed;
    internal ReadOnlyMemory<byte> Video => _pixels;
    internal GameAndWatchLcdDisplay(IReadOnlyList<GameAndWatchLcdPath> paths, IReadOnlyDictionary<string, string[]> bindings,
        int width, int height, uint background, int outputOffsetX = 0, int outputOffsetY = 0)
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
            _canvas.Scale(width, height); initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }
    /// <summary>Prépare le décor imprimé fixe à la résolution de sortie, sans modifier ses contours.</summary>
    internal void PrepareBackground(string? group = null)
    {
        if (_preparedBackground is not null) throw new InvalidOperationException("Le décor fixe est déjà préparé.");
        Begin(); if (group is not null) Show(group);
        _preparedBackground = _bitmap.GetPixelSpan().ToArray();
        _preparedBackgroundGroup = group;
    }

    internal void PrepareLcd()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_preparedBackground is null || _lcdCache is not null) throw new InvalidOperationException();
        var background = new HashSet<SKPath>(ReferenceEqualityComparer.Instance);
        if (_preparedBackgroundGroup is not null)
            foreach (var name in _bindings[_preparedBackgroundGroup])
                foreach (var shape in _shapes[name]) background.Add(shape.Path);
        uint? lcdColor = null;
        var colored = false;
        foreach (var shape in _orderedShapes)
            if (!background.Contains(shape.Path))
            {
                if ((shape.Color >> 24) != 255)
                    throw new InvalidOperationException("Cette préparation nécessite des segments opaques.");
                if (lcdColor is uint color && color != shape.Color) colored = true;
                lcdColor = shape.Color;
            }
        _lcdCache = new(ReferenceEqualityComparer.Instance);
        using var scratch = new SKBitmap(_bitmap.Width, _bitmap.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(scratch);
        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        var matrix = _canvas.TotalMatrix;
        canvas.SetMatrix(matrix);
        var basePixels = MemoryMarshal.Cast<byte, uint>(_preparedBackground.AsSpan());
        if (colored)
        {
            _coloredLcdCache = new(StringComparer.Ordinal);
            using var coverage = new SKBitmap(_bitmap.Width, _bitmap.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            using var coverageCanvas = new SKCanvas(coverage);
            using var coveragePaint = new SKPaint { Color = SKColors.White, IsAntialias = true, Style = SKPaintStyle.Fill };
            coverageCanvas.SetMatrix(matrix);
            foreach (var binding in _bindings)
            {
                var hasBackground = false;
                foreach (var name in binding.Value)
                    foreach (var shape in _shapes[name])
                        if (background.Contains(shape.Path)) hasBackground = true;
                if (hasBackground) continue;
                _preparedBackground.AsSpan().CopyTo(scratch.GetPixelSpan());
                coverageCanvas.Clear(SKColors.Black);
                var left = _bitmap.Width; var top = _bitmap.Height; var right = 0; var bottom = 0;
                foreach (var name in binding.Value)
                    foreach (var shape in _shapes[name])
                    {
                        paint.Color = new SKColor(shape.Color); canvas.DrawPath(shape.Path, paint);
                        coverageCanvas.DrawPath(shape.Path, coveragePaint);
                        var bounds = matrix.MapRect(shape.Path.TightBounds);
                        left = Math.Min(left, Math.Clamp((int)Math.Floor(bounds.Left) - 1, 0, _bitmap.Width));
                        top = Math.Min(top, Math.Clamp((int)Math.Floor(bounds.Top) - 1, 0, _bitmap.Height));
                        right = Math.Max(right, Math.Clamp((int)Math.Ceiling(bounds.Right) + 1, 0, _bitmap.Width));
                        bottom = Math.Max(bottom, Math.Clamp((int)Math.Ceiling(bounds.Bottom) + 1, 0, _bitmap.Height));
                    }
                var spans = new List<LcdSpan>();
                var source = scratch.GetPixelSpan();
                var mask = MemoryMarshal.Cast<byte, uint>(coverage.GetPixelSpan());
                for (var row = top; row < bottom; row++)
                {
                    var index = row * (scratch.RowBytes / 4) + left;
                    var end = row * (scratch.RowBytes / 4) + right;
                    while (index < end)
                    {
                        if ((mask[index] & 0x00ffffff) == 0) { index++; continue; }
                        var first = index++;
                        while (index < end && (mask[index] & 0x00ffffff) != 0) index++;
                        spans.Add(new(first * 4, source.Slice(first * 4, (index - first) * 4).ToArray()));
                    }
                }
                _coloredLcdCache.Add(binding.Key, spans.ToArray());
            }
            return;
        }
        foreach (var shape in _orderedShapes)
        {
            if (background.Contains(shape.Path)) continue;
            _preparedBackground.AsSpan().CopyTo(scratch.GetPixelSpan());
            paint.Color = new SKColor(shape.Color);
            canvas.DrawPath(shape.Path, paint);
            var bounds = matrix.MapRect(shape.Path.TightBounds);
            var left = Math.Clamp((int)Math.Floor(bounds.Left) - 1, 0, _bitmap.Width);
            var top = Math.Clamp((int)Math.Floor(bounds.Top) - 1, 0, _bitmap.Height);
            var right = Math.Clamp((int)Math.Ceiling(bounds.Right) + 1, 0, _bitmap.Width);
            var bottom = Math.Clamp((int)Math.Ceiling(bounds.Bottom) + 1, 0, _bitmap.Height);
            var source = scratch.GetPixelSpan();
            var pixels = MemoryMarshal.Cast<byte, uint>(source);
            var spans = new List<LcdSpan>();
            for (var row = top; row < bottom; row++)
            {
                var index = row * (scratch.RowBytes / 4) + left;
                var end = row * (scratch.RowBytes / 4) + right;
                while (index < end)
                {
                    if (pixels[index] == basePixels[index]) { index++; continue; }
                    var first = index++;
                    while (index < end && pixels[index] != basePixels[index]) index++;
                    spans.Add(new(first * 4, source.Slice(first * 4, (index - first) * 4).ToArray()));
                }
            }
            _lcdCache.Add(shape.Path, spans.ToArray());
        }
    }
    internal void Begin()
    {
        if (_preparedBackground is null) _canvas.Clear(new SKColor(_background));
        else _preparedBackground.AsSpan().CopyTo(_bitmap.GetPixelSpan());
    }

    internal void Show(string name, string? variant = null)
    {
        if (_preparedBackgroundGroup is not null && variant is null && name == _preparedBackgroundGroup) return;
        var key = variant is null ? name : name + ":" + variant;
        var segments = _bindings[key];
        if (_coloredLcdCache is not null && _coloredLcdCache.TryGetValue(key, out var prepared))
        {
            var target = _bitmap.GetPixelSpan(); var original = _preparedBackground!.AsSpan();
            var covered = false;
            foreach (var span in prepared)
                if (!target.Slice(span.Offset, span.Pixels.Length).SequenceEqual(original.Slice(span.Offset, span.Pixels.Length)))
                { covered = true; break; }
            if (!covered)
            {
                foreach (var span in prepared) span.Pixels.AsSpan().CopyTo(target.Slice(span.Offset, span.Pixels.Length));
                return;
            }
        }
        if (_lcdCache is null)
        {
            foreach (var segment in segments)
                foreach (var shape in _shapes[segment])
                {
                    _paint.Color = new SKColor(shape.Color);
                    _canvas.DrawPath(shape.Path, _paint);
                }
            return;
        }
        var pixels = _bitmap.GetPixelSpan();
        var background = _preparedBackground!.AsSpan();
        foreach (var segment in segments)
            foreach (var shape in _shapes[segment])
            {
                if (_lcdCache.TryGetValue(shape.Path, out var spans))
                {
                    var covered = false;
                    foreach (var span in spans)
                        if (!pixels.Slice(span.Offset, span.Pixels.Length).SequenceEqual(background.Slice(span.Offset, span.Pixels.Length)))
                        { covered = true; break; }
                    if (!covered)
                    {
                        foreach (var span in spans) span.Pixels.AsSpan().CopyTo(pixels.Slice(span.Offset, span.Pixels.Length));
                        continue;
                    }
                }
                // Conserver le mélange Skia exact lorsque deux segments se recouvrent.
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
        if (_disposed) return; _disposed = true; _lcdCache = null; _coloredLcdCache = null;
        try { _canvas?.Dispose(); }
        finally { try { _bitmap?.Dispose(); } finally { try { _paint.Dispose(); } finally { foreach (var group in _shapes.Values) foreach (var shape in group) shape.Path.Dispose(); } } }
    }
}
