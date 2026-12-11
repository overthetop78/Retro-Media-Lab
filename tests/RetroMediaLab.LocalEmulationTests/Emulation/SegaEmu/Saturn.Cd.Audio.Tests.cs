using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;

public sealed class SaturnCdAudioTests
{
    private delegate void ExternalMixer(Span<int> left, Span<int> right);
    [Theory]
    [InlineData(352796)]
    [InlineData(352805)]
    [InlineData(705609)]
    public void MpegCircularInputPreservesTheLatestBytesAndWrapsStereoFrames(int length)
    {
        const int capacity = 2 * 75 * 2352;
        byte[] source = new byte[length];
        for (int i = 0; i < source.Length; i++) source[i] = unchecked((byte)(i * 13 + 19));
        SaturnCdAudio audio = new(false, _ => { }, _ => { });
        // Split the write so both ordinary boundary crossing and oversized writes run.
        int prefix = Math.Min(capacity - 4, length);
        audio.ReceiveMpeg(source.AsSpan(0, prefix));
        audio.ReceiveMpeg(source.AsSpan(prefix));
        Scsp chip = new(new Scsp.RegisterConnections(() => { }, () => 12345)
            { ReadExternalBlock = audio.ReadBlock, ReleaseExternalBlock = audio.CompleteRead }, false);
        try
        {
            int retained = Math.Min(length, capacity);
            int start = length - retained;
            int[] left = new int[retained / 4], right = new int[retained / 4];
            var mix = typeof(Scsp).GetMethod("MixExternalBlock", BindingFlags.NonPublic | BindingFlags.Instance)!
                .CreateDelegate<ExternalMixer>(chip);
            mix(left, right);
            for (int i = 0; i < left.Length; i++)
            {
                int p = start + i * 4;
                Assert.Equal(unchecked((short)(source[p] | source[p + 1] << 8)), left[i]);
                Assert.Equal(unchecked((short)(source[p + 2] | source[p + 3] << 8)), right[i]);
            }
            audio.ReadBlock(1, out var first, out var second);
            Assert.True(first.IsEmpty && second.IsEmpty);
            audio.CompleteRead();
            audio.Clear();
            audio.ReceiveMpeg(new byte[] { 1, 2, 3 });
            audio.ReadSample(out short l, out short r);
            Assert.Equal((0, 0), ((int)l, (int)r));
            audio.ReceiveMpeg(new byte[] { 4 });
            audio.ReadSample(out l, out r);
            Assert.Equal((0x0201, 0x0403), ((int)l, (int)r));
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void SectorAudioRetainsDelayAndCommitsOnlyAfterBorrowedDataIsMixed()
    {
        SaturnCdAudio audio = new(true, _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        byte[] sector = new byte[2352];
        for (int i = 0; i < sector.Length; i++) sector[i] = unchecked((byte)i);
        audio.ReceiveCdda(sector);
        audio.ReadBlock(588, out var first, out var second);
        Assert.Equal(488 * 4, first.Length + second.Length);
        Assert.True(first.SequenceEqual(sector.AsSpan(0, 488 * 4)));
        var cursor = typeof(SaturnCdAudio).GetField("_scsp2CddaNextOut", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Assert.Equal(0, cursor.GetValue(audio));
        audio.CompleteRead();
        Assert.Equal(488 * 4, cursor.GetValue(audio));
        audio.ReadBlock(588, out first, out second);
        Assert.Equal(100 * 4, first.Length + second.Length);
        Assert.True(first.SequenceEqual(sector.AsSpan(488 * 4)));
        audio.CompleteRead();
        audio.Clear();
        audio.ReadBlock(588, out first, out second);
        Assert.True(first.IsEmpty && second.IsEmpty);
        audio.CompleteRead();
        audio.ReceiveCdda(sector);
        audio.ReadBlock(100, out first, out second);
        Assert.True(first.IsEmpty && second.IsEmpty);
        audio.CompleteRead();
        audio.ReadBlock(588, out first, out second);
        Assert.Equal(2352, first.Length + second.Length);
        audio.CompleteRead();
    }

}
