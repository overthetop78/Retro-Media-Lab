using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
/// <summary>Décodage des segments propres à Ball ; tracé confié au renderer LCD commun.</summary>
internal sealed class BallLcdDecoder : IDisposable
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly bool[] _visible = new bool[BallLcdPaths.Segments.Length];
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);
    private readonly int[,,] _digits = new int[4, 2, 4];
    private bool _disposed;
    internal ReadOnlyMemory<byte> Video => _display.Video;
    internal int ActiveSegments => _visible.Count(value => value);
    internal BallLcdDecoder()
    {
        for (var index = 0; index < BallLcdPaths.Segments.Length; index++)
            _indices.Add(BallLcdPaths.Segments[index].Name, index);
        for (var digit = 0; digit < 4; digit++)
        for (var common = 0; common < 2; common++)
        for (var bit = 0; bit < 4; bit++)
            _digits[digit, common, bit] = _indices.GetValueOrDefault($"{digit}.{bit}.{common}", -1);
        _display = new GameAndWatchLcdDisplay(
            BallLcdPaths.Segments.Select(segment => new GameAndWatchLcdPath(segment.Name, segment.Path, 0xff000000)).ToArray(),
            new Dictionary<string, string[]>(), BallConstants.Width, BallConstants.Height, BallDisplayConstants.LcdBackgroundArgb);
        var initialized = false;
        try { _display.PrepareBackground(); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }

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
    internal void Render() => _display.Render(_visible);
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _display.Dispose();
    }
}
