using SkiaSharp;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
/// <summary>LCD fixe de Flagman : contours précalculés et tampon vidéo réutilisé.</summary>
internal sealed class FlagmanDisplay : IDisposable
{
    private readonly SKPath[] _paths = new SKPath[FlagmanLcdPaths.Segments.Length];
    private readonly bool[] _visible = new bool[FlagmanLcdPaths.Segments.Length];
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);
    private readonly int[,,] _digits = new int[4, 2, 4];
    private readonly SKPaint _paint = new() { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKBitmap _bitmap;
    private readonly SKCanvas _canvas;
    private readonly byte[] _pixels = new byte[FlagmanConstants.Width * FlagmanConstants.Height * FlagmanConstants.BytesPerPixel];
    private bool _disposed;
    internal ReadOnlyMemory<byte> Video => _pixels;
    internal int ActiveSegments => _visible.Count(value => value);
    internal FlagmanDisplay()
    {
        var initialized = false;
        try
        {
            for (var index = 0; index < _paths.Length; index++)
            {
                var segment = FlagmanLcdPaths.Segments[index];
                _indices.Add(segment.Name, index);
                _paths[index] = SKPath.ParseSvgPathData(segment.Path) ?? throw new InvalidOperationException(nameof(FlagmanLcdPaths));
            }
            for (var digit = 0; digit < 4; digit++)
            for (var common = 0; common < 2; common++)
            for (var bit = 0; bit < 4; bit++)
                _digits[digit, common, bit] = _indices.GetValueOrDefault($"{digit + 3}.{bit}.{common}", -1);
            _bitmap = new SKBitmap(FlagmanConstants.Width, FlagmanConstants.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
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
            var bits = common == 0 ? FlagmanGameTables.DigitLow[value] : FlagmanGameTables.DigitHigh[value];
            if (column == 0) bits = (byte)(common == 1 && value == 1 ? 1 : 0);
            for (var bit = 0; bit < 4; bit++)
            {
                var index = _digits[column, common, bit];
                if (index >= 0) _visible[index] = (bits & (1 << bit)) != 0;
            }
        }
    }
    internal void Render()
    {
        _canvas.Clear(new SKColor(FlagmanConstants.LcdBackground));
        _canvas.Save();
        try
        {
            _canvas.Scale((float)FlagmanConstants.Width / FlagmanLcdPaths.Width, (float)FlagmanConstants.Height / FlagmanLcdPaths.Height);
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
