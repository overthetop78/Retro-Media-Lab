using System.Buffers.Binary;
using System.Reflection;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Video.Sega.VDP;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class VdpOutputTests
{
    private delegate void MergeLine(ArrayPointer<byte> first, ArrayPointer<byte> second,
        ArrayPointer<byte> output, ArrayPointer<byte> lookup, int width);

    [Theory]
    [InlineData(0, false, 0, 0, 3)]
    [InlineData(128, false, 0, 8, 3)]
    [InlineData(255, true, 0, 8, 3)]
    [InlineData(128, true, 1, 8, 3)]
    [InlineData(0, true, 0, 0, 3)]
    [InlineData(255, false, 0, 8, -3)]
    [InlineData(128, false, 0, 8, -2)]
    [InlineData(255, true, 1, 8, 260)]
    public void RemapPreservesEveryColorPreviousPixelAndRow(int lcd, bool interlace, int parity, int border, int line)
    {
        const int pitch = 4096;
        byte[] framebuffer = new byte[pitch * 32];
        for (int offset = 0; offset < framebuffer.Length; offset += 4)
            BinaryPrimitives.WriteUInt32LittleEndian(framebuffer.AsSpan(offset),
                0xa0000000u | ((uint)(offset * 13 & 255) << 16)
                | ((uint)(offset * 7 & 255) << 8) | (uint)(offset * 3 & 255));
        var vdp = new Vdp(Vdp.SYSTEM_MD, null!, new() { lcd = lcd, render = interlace ? 1 : 0 },
            framebuffer, 1024, 32, pitch)
        {
            ViewportWidth = border == 0 ? 256 : 320, ViewportX = border, ViewportY = 2,
            lines_per_frame = 262, interlaced = interlace ? (byte)1 : (byte)0, odd_frame = (byte)parity
        };
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var palette = (uint[])typeof(Vdp).GetField("pixel", flags)!.GetValue(vdp)!;
        var source = (byte[])typeof(Vdp).GetField("linebuf", flags)!.GetValue(vdp)!;
        for (int color = 0; color < 256; color++)
            palette[color] = 0xa0000000u | ((uint)color << 16) | ((uint)(255 - color) << 8) | (uint)(color ^ 0x55);
        for (int x = 0; x < source.Length; x++) source[x] = (byte)(x * 37);
        byte[] expected = (byte[])framebuffer.Clone();
        int row = (line + 2) % 262;
        if (row >= 0)
        {
            if (interlace) row = row * 2 + parity;
            int width = vdp.ViewportWidth + 2 * border;
            for (int x = 0; x < width; x++)
            {
                uint value = palette[source[32 - border + x]];
                int offset = row * pitch + x * 4;
                if (lcd != 0)
                {
                    uint previous = BinaryPrimitives.ReadUInt32LittleEndian(expected.AsSpan(offset));
                    uint red = Decay((byte)(value >> 16), (byte)(previous >> 16), lcd);
                    uint green = Decay((byte)(value >> 8), (byte)(previous >> 8), lcd);
                    uint blue = Decay((byte)value, (byte)previous, lcd);
                    value = 0xff000000u | red << 16 | green << 8 | blue;
                }
                BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(offset), value);
            }
        }
        var remap = typeof(Vdp).GetMethod("remap_line_32", flags)!.CreateDelegate<Action<int>>(vdp);
        remap(line);
        Assert.Equal(expected, framebuffer);

        static byte Decay(byte current, byte previous, int lcd)
            => (byte)(current + ((lcd * Math.Max(0, previous - current)) >> 8));
    }

    [Theory]
    [InlineData(65536, false)]
    [InlineData(65536, true)]
    [InlineData(256, false)]
    [InlineData(256, true)]
    [InlineData(320, false)]
    [InlineData(320, true)]
    [InlineData(336, false)]
    [InlineData(336, true)]
    public void MergePreservesLookupPriorityAndAliasedLines(int width, bool alias)
    {
        var vdp = new Vdp(Vdp.SYSTEM_MD, null!, new(), new byte[4096], 1024, 1, 4096);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var merge = typeof(Vdp).GetMethod("merge", flags)!.CreateDelegate<MergeLine>(vdp);
        var lookup = (byte[])typeof(Vdp).GetField("lut", flags)!.GetValue(vdp)!;
        byte[] first = new byte[width + 8], second = new byte[width + 12];
        for (int x = 0; x < width; x++)
        {
            first[x + 3] = (byte)x;
            second[x + 5] = (byte)(x >> 8);
        }
        for (int table = 0; table < 6; table++)
        {
            byte[] output = Enumerable.Repeat((byte)0xac, width + 12).ToArray();
            if (alias) second.CopyTo(output, 0);
            byte[] expected = (byte[])output.Clone();
            for (int x = 0; x < width; x++)
                expected[x + 5] = lookup[table * 65536 + (second[x + 5] << 8) + first[x + 3]];
            merge(new(first, 3), new(alias ? output : second, 5), new(output, 5),
                new(lookup, table * 65536), width);
            Assert.Equal(expected, output);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MergeWithNoPixelsLeavesTheDestinationUntouched(int width)
    {
        var vdp = new Vdp(Vdp.SYSTEM_MD, null!, new(), new byte[4096], 1024, 1, 4096);
        var merge = typeof(Vdp).GetMethod("merge", BindingFlags.Instance | BindingFlags.NonPublic)!
            .CreateDelegate<MergeLine>(vdp);
        byte[] output = [0xac, 0xbd];
        merge(new(Array.Empty<byte>()), new(Array.Empty<byte>()), new(output), new(Array.Empty<byte>()), width);
        Assert.Equal(new byte[] { 0xac, 0xbd }, output);
    }

    [Theory]
    [InlineData(256, 0, 0, false, 0xff204060u)]
    [InlineData(320, 8, 0, true, 0xff204060u)]
    [InlineData(256, 8, 128, false, 0xff507090u)]
    [InlineData(320, 0, 128, true, 0xff507090u)]
    [InlineData(256, 0, 255, true, 0xff7f9fbfu)]
    [InlineData(320, 8, 255, false, 0xff7f9fbfu)]
    public void OutputPreservesColorsLcdBordersAndInterlacedRows(int width, int border, int lcd, bool interlace, uint expected)
    {
        const int pitch = 4096;
        byte[] framebuffer = new byte[pitch * 32];
        for (int i = 0; i < framebuffer.Length; i += 4)
            BinaryPrimitives.WriteUInt32LittleEndian(framebuffer.AsSpan(i), 0xff80a0c0);
        var vdp = new Vdp(Vdp.SYSTEM_MD, null!, new() { lcd = lcd, render = interlace ? 1 : 0 }, framebuffer, 1024, 32, pitch)
        {
            ViewportWidth = width, ViewportX = border, ViewportY = 2,
            lines_per_frame = 262, interlaced = interlace ? (byte)1 : (byte)0, odd_frame = 1
        };
        var palette = (uint[])typeof(Vdp).GetField("pixel", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(vdp)!;
        palette[64] = 0xff204060;
        int outputRow = interlace ? 11 : 5, calls = 0;
        vdp.LineRendered = line =>
        {
            Assert.Equal(3, line);
            Assert.Equal(expected, BinaryPrimitives.ReadUInt32LittleEndian(framebuffer.AsSpan(outputRow * pitch)));
            calls++;
        };
        try
        {
            vdp.BlankLine(3, -border, width + 2 * border);
            Assert.Equal(1, calls);
            for (int x = 0; x < width + 2 * border; x++)
                Assert.Equal(expected, BinaryPrimitives.ReadUInt32LittleEndian(framebuffer.AsSpan(outputRow * pitch + x * 4)));
            Assert.Equal(0xff80a0c0u, BinaryPrimitives.ReadUInt32LittleEndian(framebuffer.AsSpan(outputRow * pitch - 4)));
            Assert.Equal(0xff80a0c0u, BinaryPrimitives.ReadUInt32LittleEndian(framebuffer.AsSpan(outputRow * pitch + (width + 2 * border) * 4)));
        }
        finally { vdp.LineRendered = null; }
    }

    [Theory, InlineData(8), InlineData(15), InlineData(16), InlineData(32)]
    public void NotificationFollowsTheConvertedPixelsInEveryDepth(int depth)
    {
        byte[] framebuffer = new byte[4096 * 4];
        var vdp = new Vdp(Vdp.SYSTEM_MD, null!, new() { PixelDepth = depth }, framebuffer, 1024, 4, 4096)
        { lines_per_frame = 262 };
        ((uint[])typeof(Vdp).GetField("pixel", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(vdp)!)[64] = 0xff204060;
        int calls = 0;
        vdp.LineRendered = line =>
        {
            uint actual = depth == 8 ? framebuffer[0] : depth == 32
                ? BinaryPrimitives.ReadUInt32LittleEndian(framebuffer)
                : BinaryPrimitives.ReadUInt16LittleEndian(framebuffer);
            Assert.Equal(depth == 8 ? 0x60u : depth == 32 ? 0xff204060u : 0x4060u, actual);
            calls++;
        };
        try { vdp.BlankLine(0, 0, 256); Assert.Equal(1, calls); }
        finally { vdp.LineRendered = null; }
    }
}
