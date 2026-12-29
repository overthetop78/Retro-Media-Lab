using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Constants;
using RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Interfaces;

namespace RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Services;

/// <summary>Interface vidéo M58741P, raccordée ici dans son mode bitmap monochrome à mémoire externe.</summary>
/// <remarks>Le diviseur d’attente HOLD du CPU et le mode couleur non documenté ne sont pas simulés.</remarks>
public sealed class M58741P
{
    private readonly IM58741PMemory _memory;
    private readonly byte[] _video = new byte[M58741PConstants.Width * M58741PConstants.Height * M58741PConstants.BytesPerPixel];
    public M58741P(IM58741PMemory memory) => _memory = memory ?? throw new ArgumentNullException(nameof(memory));
    public int Width => M58741PConstants.Width;
    public int Height => M58741PConstants.Height;
    public ReadOnlyMemory<byte> Video => _video;
    public void Write(ushort address, byte value)
    {
        if ((address & M58741PConstants.UnusedAddressMask) != 0) return;
        var pixel = ((address >> 8 & M58741PConstants.ColumnMask) * M58741PConstants.Width) | (address & M58741PConstants.ColumnMask);
        var index = pixel >> 3; var mask = 1 << (pixel & 7);
        _memory.WriteVideoByte(index, (byte)((_memory.ReadVideoByte(index) & ~mask) | ((value & 1) != 0 ? mask : 0)));
    }
    public void RunFrame()
    {
        var output = MemoryMarshal.Cast<byte, uint>(_video.AsSpan());
        for (var y = 0; y < M58741PConstants.LogicalHeight; y++)
        {
            var line = output.Slice(y * M58741PConstants.ScanlineRepeat * Width, Width);
            for (var x = 0; x < Width; x += 8)
            {
                var packed = _memory.ReadVideoByte(y * Width / 8 + x / 8);
                for (var bit = 0; bit < 8; bit++) line[x + bit] = (packed & (1 << bit)) != 0 ? M58741PConstants.Foreground : M58741PConstants.Background;
            }
            for (var repeat = 1; repeat < M58741PConstants.ScanlineRepeat; repeat++) line.CopyTo(output.Slice((y * M58741PConstants.ScanlineRepeat + repeat) * Width, Width));
        }
    }
}
