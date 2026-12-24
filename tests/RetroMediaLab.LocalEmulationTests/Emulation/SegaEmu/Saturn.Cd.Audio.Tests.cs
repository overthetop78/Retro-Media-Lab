using System.Linq;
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
            audio.ReadBlock(1, out _, out var first, out var second);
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
        audio.ReadBlock(588, out int leadingSilence, out var first, out var second);
        Assert.Equal(100, leadingSilence);
        Assert.Equal(488 * 4, first.Length + second.Length);
        Assert.True(first.SequenceEqual(sector.AsSpan(0, 488 * 4)));
        var cursor = typeof(SaturnCdAudio).GetField("_scsp2CddaNextOut", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Assert.Equal(0, cursor.GetValue(audio));
        audio.CompleteRead();
        Assert.Equal(488 * 4, cursor.GetValue(audio));
        audio.ReadBlock(588, out leadingSilence, out first, out second);
        Assert.Equal(0, leadingSilence);
        Assert.Equal(100 * 4, first.Length + second.Length);
        Assert.True(first.SequenceEqual(sector.AsSpan(488 * 4)));
        audio.CompleteRead();
        audio.Clear();
        audio.ReadBlock(588, out leadingSilence, out first, out second);
        Assert.True(first.IsEmpty && second.IsEmpty);
        audio.CompleteRead();
        audio.ReceiveCdda(sector);
        audio.ReadBlock(100, out leadingSilence, out first, out second);
        Assert.True(first.IsEmpty && second.IsEmpty);
        audio.CompleteRead();
        audio.ReadBlock(588, out leadingSilence, out first, out second);
        Assert.Equal(2352, first.Length + second.Length);
        audio.CompleteRead();
    }

    [Fact]
    public void SectorMixerPreservesLeadingSilenceInsideTheBlock()
    {
        SaturnCdAudio audio = new(true, _ => { }, _ => { });
        byte[] sector = new byte[2352];
        for (int i = 0; i < sector.Length; i += 4)
        {
            sector[i] = 1;
            sector[i + 2] = 2;
        }
        audio.ReceiveCdda(sector);
        Scsp chip = new(new Scsp.RegisterConnections(() => { }, () => 12345)
            { ReadExternalBlock = audio.ReadBlock, ReleaseExternalBlock = audio.CompleteRead }, false);
        try
        {
            int[] left = new int[588], right = new int[588];
            var mix = typeof(Scsp).GetMethod("MixExternalBlock", BindingFlags.NonPublic | BindingFlags.Instance)!
                .CreateDelegate<ExternalMixer>(chip);
            mix(left, right);
            for (int i = 0; i < 588; i++)
            {
                Assert.Equal(i < 100 ? 0 : 1, left[i]);
                Assert.Equal(i < 100 ? 0 : 2, right[i]);
            }
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void FullSectorRingRetainsQueuedAudioAndAcceptsDataAfterConsumption()
    {
        SaturnCdAudio audio = new(true, _ => { }, _ => { });
        byte[] firstSector = Enumerable.Repeat((byte)1, 2352).ToArray();
        byte[] secondSector = Enumerable.Repeat((byte)2, 2352).ToArray();
        byte[] thirdSector = Enumerable.Repeat((byte)3, 2352).ToArray();
        audio.ReceiveCdda(firstSector);
        audio.ReceiveCdda(secondSector);
        audio.ReceiveCdda(thirdSector);
        audio.ReadBlock(1276, out int leadingSilence, out var first, out var second);
        Assert.Equal(100, leadingSilence);
        Assert.Equal(4704, first.Length + second.Length);
        Assert.True(first[..2352].SequenceEqual(firstSector));
        Assert.True(first[2352..].SequenceEqual(secondSector));
        audio.CompleteRead();
        audio.ReceiveCdda(thirdSector);
        audio.ReadBlock(688, out leadingSilence, out first, out second);
        Assert.Equal(100, leadingSilence);
        Assert.Equal(2352, first.Length + second.Length);
        Assert.True(first.SequenceEqual(thirdSector));
        audio.CompleteRead();
    }

}
