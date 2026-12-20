using System.Runtime.InteropServices;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class Video
{
    private uint[] _renderedWords = [];
    private byte[] _renderedPixels = [];

    private byte[] RenderCachedScanout()
    {
        var height = OutputHeight;
        if (_renderedPixels.Length != VideoConstants.Width * height * VideoConstants.PackedPixelBytes)
        {
            _renderedPixels = new byte[VideoConstants.Width * height * VideoConstants.PackedPixelBytes];
            _renderedWords = new uint[VideoConstants.ScanoutWordsPerLine * height];
        }
        var pixels = MemoryMarshal.Cast<byte, ulong>(_renderedPixels.AsSpan());
        for (var line = 0; line < Height; line++)
        {
            var sourceStart = line * VideoConstants.ScanoutWordsPerLine;
            UpdateRenderLine(_completed.AsSpan(sourceStart, VideoConstants.ScanoutWordsPerLine), line, pixels);
        }
        // Le cache reste privé. Chaque destinataire possède un instantané indépendant.
        return _renderedPixels.ToArray();
    }

    private void UpdateRenderLine(ReadOnlySpan<uint> source, int line, Span<ulong> pixels)
    {
        var retained = _renderedWords.AsSpan(line * VideoConstants.ScanoutWordsPerLine, VideoConstants.ScanoutWordsPerLine);
        if (source.SequenceEqual(retained)) return;
        source.CopyTo(retained);
        var destination = line * VideoConstants.ScanoutWordsPerLine * VideoConstants.ScanoutPairsPerWord;
        for (var word = 0; word < VideoConstants.ScanoutWordsPerLine; word++)
        {
            var packed = source[word];
            var target = destination + word * VideoConstants.ScanoutPairsPerWord;
            if (packed == 0)
            {
                pixels.Slice(target, VideoConstants.ScanoutPairsPerWord).Clear();
                continue;
            }
            for (var pair = 0; pair < VideoConstants.ScanoutPairsPerWord; pair++)
            {
                pixels[target + pair] = ScanoutPixelPairs[packed & VideoConstants.ScanoutPairMask];
                packed >>= VideoConstants.ScanoutPairBits;
            }
        }
    }
}
