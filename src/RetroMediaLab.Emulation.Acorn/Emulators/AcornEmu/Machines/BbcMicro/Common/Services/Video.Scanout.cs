using System.Runtime.InteropServices;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class Video
{
    // Un index nul représente un pixel non écrit. Noir et blanc sont communs aux
    // deux palettes ; les six niveaux gris occupent les derniers index.
    private static readonly uint[] ColourScanoutLookup = CreateScanoutLookup(false);
    private static readonly uint[] MonochromeScanoutLookup = CreateScanoutLookup(true);
    private static readonly uint[] ScanoutPixels = CreateScanoutPixels();
    private static readonly ulong[] ScanoutPixelPairs = CreateScanoutPixelPairs();
    private uint[] _scanoutLookup = ColourScanoutLookup;

    private static uint[] CreateScanoutLookup(bool monochrome)
    {
        var lookup = new uint[VideoConstants.ScanoutHalfMask + 1];
        for (var pattern = 0; pattern < lookup.Length; pattern++)
        {
            uint packed = 0;
            for (var pixel = 0; pixel < VideoConstants.ScanoutHalfPixels; pixel++)
            {
                var colour = (pattern >> (pixel * VideoConstants.ColourBits)) & VideoConstants.ColourMask;
                var index = monochrome && colour != 0 && colour != VideoConstants.ColourMask
                    ? colour + VideoConstants.ScanoutMonochromeOffset : colour + 1;
                packed |= (uint)index << (pixel * VideoConstants.ScanoutPixelBits);
            }
            lookup[pattern] = packed;
        }
        return lookup;
    }

    private static uint[] CreateScanoutPixels()
    {
        var pixels = new uint[VideoConstants.ScanoutPixelMask + 1];
        for (var colour = 0; colour <= VideoConstants.ColourMask; colour++) pixels[colour + 1] = VideoConstants.PackedColours[colour];
        for (var colour = 1; colour < VideoConstants.ColourMask; colour++) pixels[colour + VideoConstants.ScanoutMonochromeOffset] = VideoConstants.PackedMonochrome[colour];
        return pixels;
    }

    private static ulong[] CreateScanoutPixelPairs()
    {
        var pairs = new ulong[VideoConstants.ScanoutPairMask + 1];
        for (var pattern = 0; pattern < pairs.Length; pattern++)
        {
            var first = ScanoutPixels[pattern & VideoConstants.ScanoutPixelMask];
            var second = ScanoutPixels[pattern >> VideoConstants.ScanoutPixelBits];
            pairs[pattern] = BitConverter.IsLittleEndian
                ? first | ((ulong)second << VideoConstants.PackedPixelBits)
                : ((ulong)first << VideoConstants.PackedPixelBits) | second;
        }
        return pairs;
    }

    private void WriteScanout(int left, int line, uint output)
    {
        var first = left < 0 ? -left : 0;
        var last = VideoConstants.Width - left;
        if (last > VideoConstants.CpuMasterDots) last = VideoConstants.CpuMasterDots;
        if (first >= last) return;
        var packed = _scanoutLookup[output & VideoConstants.ScanoutHalfMask]
            | (_scanoutLookup[(output >> VideoConstants.ScanoutHalfBits) & VideoConstants.ScanoutHalfMask] << VideoConstants.ScanoutPackedHalfBits);
        var x = left + first;
        var count = last - first;
        packed >>= first * VideoConstants.ScanoutPixelBits;
        var destination = line * VideoConstants.ScanoutWordsPerLine + x / VideoConstants.CpuMasterDots;
        var offset = x % VideoConstants.CpuMasterDots;
        if (offset == 0 && count == VideoConstants.CpuMasterDots)
        {
            _drawing[destination] = packed;
            return;
        }
        if (count == VideoConstants.CpuMasterDots)
        {
            var shift = offset * VideoConstants.ScanoutPixelBits;
            var remaining = VideoConstants.ScanoutWordBits - shift;
            var preserved = (1u << shift) - 1;
            _drawing[destination] = (_drawing[destination] & preserved) | (packed << shift);
            _drawing[destination + 1] = (_drawing[destination + 1] & ~preserved) | (packed >> remaining);
            return;
        }
        while (count > 0)
        {
            var available = VideoConstants.CpuMasterDots - offset;
            var take = count < available ? count : available;
            var bits = take * VideoConstants.ScanoutPixelBits;
            // take est au plus sept ici : le mot complet est traité au-dessus.
            var mask = (1u << bits) - 1;
            var shift = offset * VideoConstants.ScanoutPixelBits;
            _drawing[destination] = (_drawing[destination] & ~(mask << shift)) | ((packed & mask) << shift);
            packed >>= bits;
            count -= take;
            offset = 0;
            destination++;
        }
    }

}
