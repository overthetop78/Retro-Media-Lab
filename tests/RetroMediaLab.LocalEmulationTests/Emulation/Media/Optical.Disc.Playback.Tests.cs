using System.Buffers.Binary;
using System.Reflection;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using RetroMediaLab.MediaFileSystems.Interfaces;

namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

public sealed class OpticalDiscPlaybackTests
{
    [Fact]
    public void UsefulMode2PayloadsAreNotOffsetTwice()
    {
        foreach (var sample in new[] { (OpticalTrackMode.Mode2Form1Data2048, 2048), (OpticalTrackMode.Mode2Form2Data2324, 2324) })
        {
            byte[] expected = Enumerable.Range(0, sample.Item2).Select(i => (byte)(i * 17 + (i >> 8))).ToArray();
            var track = new OpticalTrackDescriptor(1, 1, sample.Item1, 0, 1, sample.Item2, 0, sample.Item2, new CountingData(expected), 0);
            using var session = Create([track]);
            byte[] data = new byte[sample.Item2];
            session.ReadDataSector(0, data, []);
            Assert.Equal(expected, data);
            byte[] rawData = new byte[2328], subheader = new byte[4];
            session.ReadDataSector(0, rawData, subheader);
            Assert.Equal(expected, rawData.AsSpan(0, sample.Item2).ToArray());
            Assert.Equal(sample.Item2 == 2324 ? 0x20 : 0, subheader[2] & 0x20);
        }
    }

    [Fact]
    public void DataLookupAndXaSubheaderPreserveRecordedBytesAndCache()
    {
        foreach (bool stored2336 in new[] { false, true })
        {
            byte[] raw = Enumerable.Range(0, 2352).Select(i => (byte)(i * 13 + (i >> 8))).ToArray();
            raw[15] = 2;
            var source = new CountingData(stored2336 ? raw.AsSpan(16).ToArray() : raw);
            var track = new OpticalTrackDescriptor(1, 1, stored2336 ? OpticalTrackMode.Mode2Data2336 : OpticalTrackMode.Mode2Raw2352,
                75, 1, stored2336 ? 2336 : 2352, stored2336 ? 8 : 24, 2048, source, 0);
            using var session = Create([track]);
            byte[] data = new byte[2328], header = new byte[4];
            session.ReadDataSector(75, data, header);
            Assert.Equal(raw.AsSpan(16, 4).ToArray(), header);
            Assert.Equal(raw.AsSpan(24).ToArray(), data);
            int calls = source.Reads;
            session.ReadDataSector(75, data, header);
            Assert.Equal(calls, source.Reads);
            session.ReadDataSector(74, data, header);
            Assert.All(data, value => Assert.Equal(0, value));
            Assert.All(header, value => Assert.Equal(0, value));
            Assert.Equal(-1, session.FindTrack(76));
            Assert.Equal(0, session.FindTrack(75));
        }
    }

    [Fact]
    public void CddaDecodesBothByteOrdersAcrossStoredPregapAndTrackEnd()
    {
        foreach (bool bigEndian in new[] { false, true })
        {
            byte[] bytes = new byte[2352 * 3];
            for (int i = 0; i < bytes.Length / 2; i++)
            {
                short value = unchecked((short)(i * 13 - 12000));
                if (bigEndian) BinaryPrimitives.WriteInt16BigEndian(bytes.AsSpan(i * 2), value);
                else BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), value);
            }
            var source = new CountingData(bytes);
            var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Audio, 75, 2, 2352, 0, 2352,
                source, 2352, storedPregapSectors: 1, storedPregapSourceOffset: 0);
            using var session = Create([track], bigEndian);
            short[] samples = new short[32];
            Assert.Equal(16, session.ReadAudio(0, -4, samples));
            for (int i = 0; i < samples.Length; i++)
                Assert.Equal(unchecked((short)(((588 - 4) * 2 + i) * 13 - 12000)), samples[i]);
            int count = source.Reads;
            session.ReadAudio(0, 12, samples);
            Assert.Equal(count, source.Reads);
            session.ReadAudio(0, -589, samples);
            Assert.Equal(0, samples[0]);
            Assert.Equal(0, samples[1]);
            session.ReadAudio(0, 1176, samples);
            Assert.All(samples, value => Assert.Equal(0, value));
        }
    }

    [Fact]
    public void UserDataAndStoredSubchannelsUseExistingReaders()
    {
        var source = new CountingData(Enumerable.Repeat((byte)0x5a, 2048).ToArray());
        var sub = new CountingData(Enumerable.Range(0, 96).Select(i => (byte)i).ToArray());
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 0, 1, 2048, 0, 2048,
            source, 0, subchannelSource: sub, subchannelBytesPerSector: 96);
        using var session = Create([track]);
        byte[] destination = new byte[2328], header = new byte[4], subchannel = new byte[96];
        session.ReadDataSector(0, destination, header);
        Assert.All(destination.AsSpan(0, 2048).ToArray(), value => Assert.Equal(0x5a, value));
        Assert.All(destination.AsSpan(2048).ToArray(), value => Assert.Equal(0, value));
        session.ReadSubchannel(0, subchannel);
        Assert.Equal(Enumerable.Range(0, 96).Select(i => (byte)i), subchannel);
        session.Dispose();
        Assert.Throws<ObjectDisposedException>(() => session.ReadDataSector(0, destination, header));
    }

    [Fact]
    public void QChecksumMatchesKnownXmodemComplementVector()
    {
        Assert.Equal(0xCE3C, OpticalSubchannelQ.ComputeChecksum("123456789"u8));
    }

    [Theory]
    [InlineData("41010203040506070809C1D8")]
    [InlineData("420102030405060708097017")]
    [InlineData("430102030405060708091F52")]
    public void GenericQDecodingPreservesAllAdrTypesAndRejectsBadCrc(string hex)
    {
        byte[] expected = Convert.FromHexString(hex);
        byte[] interleaved = new byte[96];
        for (int i = 0; i < interleaved.Length; i++)
            interleaved[i] = (byte)(0xBF | (((expected[i / 8] >> (7 - i % 8)) & 1) << 6));
        byte[] packet = Enumerable.Repeat((byte)0xAA, 13).ToArray();
        Assert.True(OpticalSubchannelQ.TryDecode(interleaved, packet));
        Assert.Equal(expected, packet[..12]);
        Assert.Equal(0xAA, packet[12]);
        interleaved[9] ^= 0x40;
        Assert.False(OpticalSubchannelQ.TryDecode(interleaved, packet));
        Assert.False(OpticalSubchannelQ.TryDecode(interleaved.AsSpan(1), packet));
        Assert.False(OpticalSubchannelQ.TryDecode(interleaved, packet.AsSpan(0, 11)));
    }

    [Fact]
    public async Task ReconstructedPositionQMatchesIndependentPacket()
    {
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048,
            0, 1, 2048, 0, 2048, new CountingData(new byte[2048]), 0);
        using var session = Create([track]);
        byte[] interleaved = new byte[96];
        await session.ReadFrameSubchannelAsync(0, 0, 150, interleaved);
        byte[] packet = new byte[12];
        Assert.True(OpticalSubchannelQ.TryDecode(interleaved, packet));
        Assert.Equal(Convert.FromHexString("410101000000000002002832"), packet);
    }

    [Theory]
    [InlineData(OpticalTrackMode.Mode1Data2048, OpticalTrackMode.Mode1Raw2352, 0, false)]
    [InlineData(OpticalTrackMode.Mode1Data2048, OpticalTrackMode.Mode1Raw2352, 0, true)]
    [InlineData(OpticalTrackMode.Mode2Form1Data2048, OpticalTrackMode.Mode2Raw2352, 0, false)]
    [InlineData(OpticalTrackMode.Mode2Form1Data2048, OpticalTrackMode.Mode2Data2336, 16, true)]
    [InlineData(OpticalTrackMode.Mode2Form1Data2048, OpticalTrackMode.Mode2FormMixData2336, 16, false)]
    [InlineData(OpticalTrackMode.Mode2Form2Data2324, OpticalTrackMode.Mode2Raw2352, 0, false)]
    [InlineData(OpticalTrackMode.Mode2Form2Data2324, OpticalTrackMode.Mode2Data2336, 16, true)]
    public async Task IntegrityOverloadsAgreeWithoutChangingStoredBytes(
        OpticalTrackMode cooked, OpticalTrackMode rawMode, int offset, bool corrupt)
    {
        int size = cooked == OpticalTrackMode.Mode2Form2Data2324 ? 2324 : 2048;
        var track = new OpticalTrackDescriptor(1, 1, cooked, 0, 1, size, 0, size,
            new CountingData(new byte[size]), 0);
        using var session = Create([track]);
        byte[] raw = new byte[2352];
        await session.ReadRawSectorAsync(0, 0, 150, raw);
        if (corrupt) raw[100] ^= 1;
        byte[] stored = raw[offset..];
        byte[] before = stored.ToArray();
        var result = OpticalSectorIntegrity.Analyze(rawMode, stored);
        OpticalSectorIntegrity.Analyze(rawMode, stored, out var edc, out var ecc, out var form);
        Assert.Equal(result, new OpticalSectorIntegrity(edc, ecc, form));
        Assert.Equal(!corrupt, edc);
        Assert.Equal(cooked == OpticalTrackMode.Mode2Form2Data2324 ? (bool?)null : !corrupt, ecc);
        Assert.Equal(before, stored);
    }

    [Fact]
    public void IntegrityPreservesUnknownAndOptionalFields()
    {
        byte[] sector = new byte[2336];
        sector[2] = sector[6] = 0x20;
        OpticalSectorIntegrity.Analyze(OpticalTrackMode.Mode2Data2336, sector, out var edc, out var ecc, out var form);
        Assert.Null(edc);
        Assert.Null(ecc);
        Assert.Equal(2, form);
        foreach (var sample in new[]
        {
            (OpticalTrackMode.Audio, sector),
            (OpticalTrackMode.Mode1Raw2352, new byte[2351]),
            (OpticalTrackMode.Mode2Data2336, new byte[2335]),
            (OpticalTrackMode.Mode2Data2336, new byte[2336])
        })
        {
            if (sample.Item2.Length == 2336 && sample.Item1 == OpticalTrackMode.Mode2Data2336)
                sample.Item2[0] = 1; // Mismatched XA copies: formless, not an integrity failure.
            var before = sample.Item2.ToArray();
            var legacy = OpticalSectorIntegrity.Analyze(sample.Item1, sample.Item2);
            OpticalSectorIntegrity.Analyze(sample.Item1, sample.Item2, out edc, out ecc, out form);
            Assert.Equal(new OpticalSectorIntegrity(null, null, null), legacy);
            Assert.Null(edc); Assert.Null(ecc); Assert.Null(form);
            Assert.Equal(before, sample.Item2);
        }
    }

    private delegate bool DecodeQ(ReadOnlySpan<byte> subchannels, Span<byte> packet);

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    public void SdkPreservesQPacketWhileSaturnFiltersPositionAdr(int adr, bool position)
    {
        byte[] expected = new byte[12];
        expected[0] = (byte)(0x40 | adr);
        BinaryPrimitives.WriteUInt16BigEndian(expected.AsSpan(10), OpticalSubchannelQ.ComputeChecksum(expected.AsSpan(0, 10)));
        byte[] pw = new byte[96];
        for (int i = 0; i < pw.Length; i++) pw[i] = (byte)((i & 0xBF) | (((expected[i / 8] >> (7 - i % 8)) & 1) << 6));
        byte[] original = pw.ToArray(), q = new byte[12];
        Assert.True(RetroMediaLab.Emulation.EmulationSdk.MediaProcessing.TryDecodeOpticalSubchannelQ(pw, q));
        Assert.Equal(expected, q);
        var type = typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR.SaturnYgrBus).Assembly.GetType(
            "RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlock")!;
        var decode = type.GetMethod("DecodeSubchannelQ", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<DecodeQ>();
        Assert.Equal(position, decode(pw, q));
        Assert.Equal(original, pw);
        pw[0] ^= 0x40;
        Assert.False(decode(pw, q));
    }

    private static OpticalDiscSession Create(OpticalTrackDescriptor[] tracks, bool bigEndian = false)
    {
        var document = MediaImageDocument.CreateUnexplored(new MediaSourceDescriptor("memory", []),
            bigEndian ? OpticalImageFormatIds.Chd : OpticalImageFormatIds.BinCue, MediaKind.Optical,
            new OpticalMediaImageRepresentation(null, tracks), [], new Dictionary<string, string>());
        return (OpticalDiscSession)typeof(OpticalDiscSession).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(MediaImageDocument)], null)!.Invoke([document]);
    }

    private sealed class CountingData(byte[] data) : IMediaRandomAccessData
    {
        public long Length => data.Length;
        public int Reads { get; private set; }
        public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            data.AsMemory(checked((int)offset), destination.Length).CopyTo(destination);
            Reads++;
            return ValueTask.CompletedTask;
        }
    }
}
