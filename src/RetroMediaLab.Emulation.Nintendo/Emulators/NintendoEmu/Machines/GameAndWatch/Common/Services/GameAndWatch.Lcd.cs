using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using SkiaSharp;
using Svg.Skia;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common.Contracts;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common.Services;

/// <summary>Prépare le fond et les segments SVG, puis produit une image vidéo LCD complète.</summary>
/// <remarks>Aucune puce ni aucun jeu n'est connu ici. Les formes sont compilées au chargement, pas à chaque trame.</remarks>
internal sealed partial class GameAndWatchLcd : IDisposable
{
    private readonly GameAndWatchLcdLayout _layout;
    private readonly ushort[] _pins;
    private readonly byte[] _decay;
    private readonly bool[] _active;
    private readonly List<(int Index, SKSvg Svg)> _segments = [];
    private SKSvg? _background;
    private SKBitmap? _bitmap;
    private SKCanvas? _canvas;
    private readonly byte[] _pixels;
    private int _ticks;
    private bool _dirty = true;
    internal int Width { get; }
    internal int Height { get; }
    internal ReadOnlyMemory<byte> Video => _pixels;
    internal int ActiveSegments => _active.Count(active => active);
    internal GameAndWatchLcd(string path, int width, int height, GameAndWatchLcdLayout layout)
    {
        Width = width; Height = height; _layout = layout;
        _pins = new ushort[layout.Groups * layout.Commons];
        _decay = new byte[_pins.Length * layout.SegmentsPerGroup]; _active = new bool[_decay.Length];
        _pixels = new byte[width * height * 4];
        var initialized = false;
        try
        {
            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            var original = XDocument.Load(reader);
            var labels = original.Descendants().Where(node => node.Name.LocalName == "title" && Regex.IsMatch(node.Value, @"^\d+\.\d+\.\d+$"))
                .Select(node => node.Value).Distinct(StringComparer.Ordinal).ToArray();
            _background = Compile(original, null, layout.BackgroundColorArgb);
            foreach (var label in labels)
            {
                var ids = label.Split('.').Select(value => int.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                if (ids[0] >= layout.Groups || ids[1] >= layout.SegmentsPerGroup || ids[2] >= layout.Commons)
                    throw new InvalidDataException(nameof(layout));
                _segments.Add(((ids[0] * layout.Commons + ids[2]) * layout.SegmentsPerGroup + ids[1], Compile(original, label)));
            }
            _bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            _canvas = new SKCanvas(_bitmap);
            Render(); initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }
    private static SKSvg Compile(XDocument original, string? selected, uint backgroundColorArgb = 0xffffffff)
    {
        var document = new XDocument(original);
        if (selected is null && backgroundColorArgb != 0xffffffff)
        {
            var fill = $"fill:#{backgroundColorArgb & 0x00ffffff:x6}";
            foreach (var rectangle in document.Descendants().Where(node => node.Name.LocalName == "rect"))
            {
                var style = rectangle.Attribute("style");
                if (style is not null && style.Value.Contains("fill:#ffffff", StringComparison.OrdinalIgnoreCase))
                    style.Value = style.Value.Replace("fill:#ffffff", fill, StringComparison.OrdinalIgnoreCase);
            }
        }
        var titles = document.Descendants().Where(node => node.Name.LocalName == "title" && Regex.IsMatch(node.Value, @"^\d+\.\d+\.\d+$")).ToArray();
        foreach (var title in titles)
            if (title.Value != selected) title.Parent!.Remove();
        if (selected is not null)
        {
            var segment = document.Descendants().Single(node => node.Name.LocalName == "title" && node.Value == selected).Parent!;
            foreach (var element in document.Root!.Elements().ToArray())
                if (element.Name.LocalName is not ("defs" or "style") && element != segment && !element.Descendants().Contains(segment)) element.Remove();
        }
        using var stream = new MemoryStream(); document.Save(stream); stream.Position = 0;
        var svg = new SKSvg(); var ready = false;
        try { svg.Load(stream); if (svg.Picture is null) throw new InvalidDataException(nameof(original)); ready = true; return svg; }
        finally { if (!ready) svg.Dispose(); }
    }
    internal void Write(int groupAndCommon, ushort value) => _pins[groupAndCommon] = value;
    internal void Advance(int oscillatorTicks)
    {
        _ticks += oscillatorTicks;
        while (_ticks >= _layout.TickPeriod)
        {
            _ticks -= _layout.TickPeriod;
            for (var pin = 0; pin < _pins.Length; pin++)
            for (var bit = 0; bit < _layout.SegmentsPerGroup; bit++)
            {
                var index = pin * _layout.SegmentsPerGroup + bit;
                if ((_pins[pin] & (1 << bit)) != 0)
                    _decay[index] = (byte)Math.Min(_decay[index] + 1, _layout.DecayPivot + _layout.DecayLength);
                else if (_decay[index] != 0) _decay[index]--;
                var active = _decay[index] >= _layout.DecayPivot;
                if (active == _active[index]) continue;
                _active[index] = active; _dirty = true;
            }
        }
    }
    internal void Render()
    {
        if (!_dirty) return;
        var canvas = _canvas!;
        canvas.Clear(new SKColor(_layout.BackgroundColorArgb));
        Draw(_background!);
        foreach (var segment in _segments) if (_active[segment.Index]) Draw(segment.Svg);
        _bitmap!.GetPixelSpan().CopyTo(_pixels); _dirty = false;
        void Draw(SKSvg svg)
        {
            var bounds = svg.Picture!.CullRect;
            canvas.Save();
            try { canvas.Scale(Width / bounds.Width, Height / bounds.Height); canvas.Translate(-bounds.Left, -bounds.Top); canvas.DrawPicture(svg.Picture); }
            finally { canvas.Restore(); }
        }
    }
    internal void Reset()
    {
        Array.Clear(_pins); Array.Clear(_decay); Array.Clear(_active); _ticks = 0; _dirty = true;
    }
    public void Dispose()
    {
        try { _canvas?.Dispose(); }
        finally
        {
            try { _bitmap?.Dispose(); }
            finally
            {
                try { foreach (var segment in _segments) segment.Svg.Dispose(); }
                finally { _background?.Dispose(); }
            }
        }
    }
}
