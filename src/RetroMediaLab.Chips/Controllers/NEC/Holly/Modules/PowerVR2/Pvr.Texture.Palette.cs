using System.IO.Hashing;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed class PvrTexturePalette(bool directXColorOrder)
{
    internal bool DirectXColorOrder { get; } = directXColorOrder;
    internal readonly uint[] Palette16Ram = new uint[1024];
    internal readonly uint[] Palette32Ram = new uint[1024];
    internal readonly uint[] PaletteHash256 = new uint[4];
    internal readonly uint[] PaletteHash16 = new uint[64];

    internal void Update(ReadOnlySpan<uint> source, uint control)
    {
        if (!DirectXColorOrder)
        {
            switch (control & 3)
            {
                case 0:
                    for (int i = 0; i < 1024; i++)
                    {
                        Palette16Ram[i] = PvrUnpacker1555.Unpack(source[i]);
                        Palette32Ram[i] = PvrUnpacker1555To32<PvrRgbaPacker>.Unpack(source[i]);
                    }
                    break;
                case 1:
                    for (int i = 0; i < 1024; i++)
                    {
                        Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(source[i]);
                        Palette32Ram[i] = PvrUnpacker565To32<PvrRgbaPacker>.Unpack(source[i]);
                    }
                    break;
                case 2:
                    for (int i = 0; i < 1024; i++)
                    {
                        Palette16Ram[i] = PvrUnpacker4444.Unpack(source[i]);
                        Palette32Ram[i] = PvrUnpacker4444To32<PvrRgbaPacker>.Unpack(source[i]);
                    }
                    break;
                case 3:
                    for (int i = 0; i < 1024; i++)
                        Palette32Ram[i] = PvrUnpacker8888<PvrRgbaPacker>.Unpack(source[i]);
                    break;
            }
        }
        else
        {
            switch (control & 3)
            {
                case 0:
                    for (int i = 0; i < 1024; i++)
                    {
                        Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(source[i]);
                        Palette32Ram[i] = PvrUnpacker1555To32<PvrBgraPacker>.Unpack(source[i]);
                    }
                    break;
                case 1:
                    for (int i = 0; i < 1024; i++)
                    {
                        Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(source[i]);
                        Palette32Ram[i] = PvrUnpacker565To32<PvrBgraPacker>.Unpack(source[i]);
                    }
                    break;
                case 2:
                    for (int i = 0; i < 1024; i++)
                    {
                        Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(source[i]);
                        Palette32Ram[i] = PvrUnpacker4444To32<PvrBgraPacker>.Unpack(source[i]);
                    }
                    break;
                case 3:
                    for (int i = 0; i < 1024; i++)
                        Palette32Ram[i] = PvrNopUnpacker<uint>.Unpack(source[i]);
                    break;
            }
        }

        for (int i = 0; i < PaletteHash16.Length; i++)
            PaletteHash16[i] = XxHash32.HashToUInt32(MemoryMarshal.AsBytes(source.Slice(i << 4, 16)), 7);
        for (int i = 0; i < PaletteHash256.Length; i++)
            PaletteHash256[i] = XxHash32.HashToUInt32(MemoryMarshal.AsBytes(source.Slice(i << 8, 256)), 7);
    }
}
