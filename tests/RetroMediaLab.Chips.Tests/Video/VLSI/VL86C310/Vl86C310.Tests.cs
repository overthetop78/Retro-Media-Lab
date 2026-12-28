using RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;
using RetroMediaLab.Chips.IO.VLSI.VL86C410.Services;
using RetroMediaLab.Chips.Memory.VLSI.VL86C110.Services;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Enums;
using System.Buffers.Binary;
using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;
using static RetroMediaLab.Chips.Tests.Shared.Arm26TestCircuits;

namespace RetroMediaLab.Chips.Tests.Video.VLSI.VL86C310;
public sealed class VidcTests
{
    [Fact]
    public void HighResolutionMonochromeKeepsItsFourSubpixelsAndOpaqueAlpha()
    {
        var memory = CreateMemory();
        var video = CreateVideo(memory, 0);
        video.HighResolutionMonochrome = true;
        for (uint address = 0; address < 1024; address += 4) memory.WritePhysicalWord(address, uint.MaxValue);
        video.Write(0x04000005);
        RunVideo(video, memory, 2);
        int start = (4 + 19 - 1) * 4;
        Assert.Equal(192, video.Width);
        Assert.Equal(0xffffff, Pixel(video, start, 0));
        Assert.Equal(0, Pixel(video, start + 1, 0));
        Assert.Equal(0xffffff, Pixel(video, start + 2, 0));
        Assert.Equal(0, Pixel(video, start + 3, 0));
        for (int subpixel = 0; subpixel < 4; subpixel++)
            Assert.Equal(byte.MaxValue, video.CompletedFrame[(start + subpixel) * 4 + 3]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void VidcSerializesLowBitsFirstInEveryDepth(int depth)
    {
        var memc = CreateMemory();
        var vidc = CreateVideo(memc, depth);
        var bits = 1 << depth;
        uint pattern = 0;
        for (var pixel = 0; pixel < 32 / bits; pixel += 2)
            pattern |= 1u << (pixel * bits);
        for (uint address = 0; address < 1024; address += 4)
            memc.WritePhysicalWord(address, pattern);
        vidc.Write(0x0400000f);
        RunVideo(vidc, memc, 2);
        var start = 4 + new[]
        {
            19,
            11,
            7,
            5
        }[depth] - 1;
        Assert.Equal(48, vidc.Width);
        Assert.Equal(2, vidc.Height);
        Assert.Equal(depth == 3 ? 0x770000 : 0xff0000, Pixel(vidc, start, 0));
        Assert.Equal(byte.MaxValue, vidc.CompletedFrame[start * 4 + 3]);
        Assert.Equal(0, Pixel(vidc, start + 1, 0));
    }

    [Fact]
    public void VidcEightBitPaletteUsesDirectHighRgbBits()
    {
        var memc = CreateMemory();
        var vidc = CreateVideo(memc, 3);
        for (uint address = 0; address < 256; address += 4)
            memc.WritePhysicalWord(address, 0xf0f0f0f0);
        vidc.Write(0x00000000);
        RunVideo(vidc, memc, 2);
        Assert.Equal(0x88cc88, Pixel(vidc, 8, 0));
    }

    [Fact]
    public void VidcCursorTransparencyPreservesUnderlyingVideoAndDmaIsLinear()
    {
        var memc = CreateMemory();
        var vidc = CreateVideo(memc, 3);
        Dma(memc, 3, 512);
        memc.WritePhysicalWord(512, 0xe1);
        vidc.Write(0x440000f0);
        vidc.Write(0x48000f00);
        vidc.Write(0x4c000fff);
        vidc.Write(0x98000000 | (3u << 13));
        Timing(vidc, Vl86C310Register.VerticalCursorStart, 0);
        Timing(vidc, Vl86C310Register.VerticalCursorEnd, 2);
        RunVideo(vidc, memc, 2);
        Assert.Equal(0x00ff00, Pixel(vidc, 8, 0));
        Assert.Equal(0, Pixel(vidc, 9, 0));
        Assert.Equal(0x0000ff, Pixel(vidc, 10, 0));
        Assert.Equal(0xffffff, Pixel(vidc, 11, 0));
    }

    [Fact]
    public void VidcInterlaceCountsTwoFieldsWithTheProgrammedHalfLine()
    {
        var memc = CreateMemory();
        var vidc = CreateVideo(memc, 3);
        vidc.Write(0xe000004f);
        Timing(vidc, Vl86C310Register.HorizontalInterlace, 16);
        Assert.Equal(576, vidc.FrameMasterClocks);
        Assert.Equal(24000000d / 576, vidc.FramesPerSecond!.Value, 8);
        for (var clock = 0; clock < 575; clock++)
            ClockVideo(vidc, memc);
        Assert.Equal(0, vidc.Frame);
        ClockVideo(vidc, memc);
        Assert.Equal(1, vidc.Frame);
    }

    [Theory]
    [InlineData(0, 768)]
    [InlineData(1, 512)]
    [InlineData(2, 384)]
    [InlineData(3, 256)]
    public void VidcReportsItsProgrammedCadenceAndClearsItAtReset(int pixelClock, int clocks)
    {
        var vidc = new Vl86C310();
        Assert.Null(vidc.FrameMasterClocks);
        Assert.Null(vidc.FramesPerSecond);
        Timing(vidc, Vl86C310Register.HorizontalCycle, 31);
        Assert.Null(vidc.FramesPerSecond);
        Timing(vidc, Vl86C310Register.VerticalCycle, 3);
        vidc.Write(0xe000000cu | (uint)pixelClock);
        Assert.Equal(clocks, vidc.FrameMasterClocks);
        Assert.Equal(24000000d / clocks, vidc.FramesPerSecond!.Value, 8);
        vidc.Reset();
        Assert.Null(vidc.FrameMasterClocks);
        Assert.Null(vidc.FramesPerSecond);
    }

    [Fact]
    public void VidcTimingWriteChangesTheCurrentFieldWithoutRestartingTheBeam()
    {
        var memory = CreateMemory();
        var video = CreateVideo(memory, 3);
        for (var clock = 0; clock < 10; clock++)
            ClockVideo(video, memory);
        Assert.Equal(10, video.HorizontalPixel);
        Timing(video, Vl86C310Register.HorizontalCycle, 15);
        Assert.Equal(10, video.HorizontalPixel);
        for (var clock = 0; clock < 117; clock++)
            ClockVideo(video, memory);
        Assert.Equal(0, video.Frame);
        ClockVideo(video, memory);
        Assert.Equal(1, video.Frame);
        video.Reset();
        Assert.Equal(1, video.BitsPerPixel);
        Assert.Equal(0u, video.Control);
        Assert.Equal(0, video.HorizontalPixel);
    }

    [Fact]
    public void VidcDepthWriteDuringDisplayImmediatelyChangesPixelDecodingAndDisplayOffset()
    {
        var memory = CreateMemory();
        var video = CreateVideo(memory, 0);
        for (uint address = 0; address < 1024; address += 4)
            memory.WritePhysicalWord(address, 0x01010101);
        video.Write(0x0400000f);
        RunVideo(video, memory, 1);
        for (var clock = 0; clock < 76; clock++)
            ClockVideo(video, memory);
        Assert.Equal(1, video.Raster);
        Assert.Equal(12, video.HorizontalPixel);
        video.Write(0xe000000f);
        Assert.Equal(8, video.BitsPerPixel);
        for (var clock = 76; clock < 256; clock++)
            ClockVideo(video, memory);
        Assert.Equal(0, Pixel(video, 10, 0));
        Assert.Equal(0x770000, Pixel(video, 11, 0));
        Assert.Equal(0x770000, Pixel(video, 22, 0));
    }

    [Fact]
    public void VidcSoundConvertsSignedLogarithmsAndIntegratesStereoMultiplexing()
    {
        var vidc = new Vl86C310();
        for (uint register = 0x60; register <= 0x7c; register += 4)
            vidc.Write((register << 24) | 1);
        vidc.Write(0xc0000001);
        vidc.SupplySoundBurst(new uint[] { 0x21202120, 0, 0, 0 });
        vidc.AdvanceMasterClocks(72);
        vidc.TakeAudioSample();
        vidc.AdvanceMasterClocks(72);
        Assert.Equal(((short)96, (short)0), vidc.TakeAudioSample());
        vidc.AdvanceMasterClocks(72);
        Assert.Equal(((short)-96, (short)0), vidc.TakeAudioSample());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(3, false)]
    [InlineData(0, true)]
    [InlineData(3, true)]
    public void ContextResumesRasterFifosAndIntegratedAudioExactly(int depth, bool interlace)
    {
        var memory = CreateMemory(); var video = CreateVideo(memory, depth);
        video.Write(0xe0000002u | (uint)(depth << 2) | (interlace ? 0x40u : 0));
        video.Write(0x0400000f); video.Write(0x440000f0);
        Timing(video, Vl86C310Register.VerticalCursorStart, 0); Timing(video, Vl86C310Register.VerticalCursorEnd, 2);
        Dma(memory, 3, 512);
        for (uint address = 0; address < 1024; address += 4) memory.WritePhysicalWord(address, 0x01010101);
        for (uint register = 0x60; register <= 0x7c; register += 4) video.Write((register << 24) | 1);
        video.Write(0xc0000001);
        var events = new List<string>(); int step = 0;
        video.VideoFrameStarted = () => { memory.BeginVideoFrame(); events.Add("video:" + step); };
        video.CursorFrameStarted = () => { memory.BeginCursorFrame(); events.Add("cursor:" + step); };
        video.FlybackChanged = high => events.Add("flyback:" + step + ":" + high);
        try
        {
            void Clock()
            {
                if (video.SoundDmaRequest) video.SupplySoundBurst(new uint[] { 0x21202120, 0x21202120, 0x21202120, 0x21202120 });
                ClockVideo(video, memory);
            }
            for (step = 0; step < 179; step++) Clock();
            byte[] snapshot = video.SaveContext(), ramSnapshot = memory.SaveContext();
            (short Left, short Right)[] Resume()
            {
                var pcm = new List<(short Left, short Right)>();
                for (step = 0; step < 1200; step++) { Clock(); if (step % 17 == 0) pcm.Add(video.TakeAudioSample()); }
                return pcm.ToArray();
            }
            events.Clear(); var expectedPcm = Resume(); var expectedEvents = events.ToArray();
            byte[] expectedFrame = (byte[])video.CompletedFrame.Clone(), expected = video.SaveContext();
            Assert.Contains(expectedPcm, sample => sample.Left != 0 || sample.Right != 0);
            Assert.Contains(expectedFrame.Where((_, index) => index % 4 != 3), value => value != 0);
            for (int repeat = 0; repeat < 3; repeat++)
            {
                events.Clear(); memory.LoadContext(ramSnapshot);
                Assert.True(video.CanLoadContext(snapshot)); video.LoadContext(snapshot); Assert.Empty(events);
                Assert.Equal(expectedPcm, Resume()); Assert.Equal(expectedEvents, events);
                Assert.Equal(expectedFrame, video.CompletedFrame); Assert.Equal(expected, video.SaveContext());
            }
            byte[] badFlag = (byte[])snapshot.Clone(); badFlag[1489] = 2;
        byte[] beforeBadFlag = video.SaveContext();
        Assert.False(video.CanLoadContext(badFlag));
        Assert.Throws<ArgumentException>(() => video.LoadContext(badFlag));
        Assert.Equal(beforeBadFlag, video.SaveContext());
        byte[] invalid = (byte[])snapshot.Clone(); invalid[0] ^= 1;
            Assert.False(video.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => video.LoadContext(invalid));
            Assert.Equal(expected, video.SaveContext());
        }
        finally { video.VideoFrameStarted = null; video.CursorFrameStarted = null; video.FlybackChanged = null; }
    }
}
