using SkiaSharp;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
/// <summary>LCD fixe de Ball : contours précalculés et tampon vidéo réutilisé.</summary>
internal sealed class BallDisplay : IDisposable
{
    private readonly SKPath[] _paths = new SKPath[BallLcdPaths.Segments.Length];
    private readonly bool[] _visible = new bool[BallLcdPaths.Segments.Length];
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);
    private readonly int[,,] _digits = new int[4, 2, 4];
    private readonly SKPaint _paint = new() { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKBitmap _bitmap;
    private readonly SKCanvas _canvas;
    private readonly byte[] _pixels = new byte[BallConstants.Width * BallConstants.Height * BallConstants.BytesPerPixel];
    private bool _disposed;
    internal ReadOnlyMemory<byte> Video => _pixels;
    internal int ActiveSegments => _visible.Count(value => value);
    internal BallDisplay()
    {
        var initialized = false;
        try
        {
            for (var index = 0; index < _paths.Length; index++)
            {
                var segment = BallLcdPaths.Segments[index];
                _indices.Add(segment.Name, index);
                _paths[index] = SKPath.ParseSvgPathData(segment.Path) ?? throw new InvalidOperationException(nameof(BallLcdPaths));
            }
            for (var digit = 0; digit < 4; digit++)
            for (var common = 0; common < 2; common++)
            for (var bit = 0; bit < 4; bit++)
                _digits[digit, common, bit] = _indices.GetValueOrDefault($"{digit}.{bit}.{common}", -1);
            _bitmap = new SKBitmap(BallConstants.Width, BallConstants.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            _canvas = new SKCanvas(_bitmap); initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }
    internal void Clear() => Array.Clear(_visible);
    internal void Show(string name) => _visible[_indices[name]] = true;
    internal void ShowGameShapes()
    {
        foreach (var pair in _indices) if (pair.Key[0] >= '4') _visible[pair.Value] = true;
    }
    internal void Digit(int column, int value)
    {
        for (var common = 0; common < 2; common++)
        {
            var bits = common == 0 ? BallGameTables.DigitLow[value] : BallGameTables.DigitHigh[value];
            for (var bit = 0; bit < 4; bit++)
            {
                var index = _digits[column, common, bit];
                if (index >= 0) _visible[index] = (bits & (1 << bit)) != 0;
            }
        }
    }
    internal void Render()
    {
        _canvas.Clear(new SKColor(BallDisplayConstants.LcdBackgroundArgb));
        _canvas.Save();
        try
        {
            _canvas.Scale((float)BallConstants.Width / BallLcdPaths.Width, (float)BallConstants.Height / BallLcdPaths.Height);
            for (var index = 0; index < _paths.Length; index++) if (_visible[index]) _canvas.DrawPath(_paths[index], _paint);
        }
        finally { _canvas.Restore(); }
        _bitmap.GetPixelSpan().CopyTo(_pixels);
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _canvas?.Dispose(); }
        finally
        {
            try { _bitmap?.Dispose(); }
            finally { try { _paint.Dispose(); } finally { foreach (var path in _paths) path?.Dispose(); } }
        }
    }
}
