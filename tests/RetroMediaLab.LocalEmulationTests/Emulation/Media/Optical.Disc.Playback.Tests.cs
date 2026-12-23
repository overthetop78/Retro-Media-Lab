using System.IO;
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
    [Theory]
    [InlineData(1, OpticalTrackMode.Mode1Raw2352)]
    [InlineData(2, OpticalTrackMode.Mode2Raw2352)]
    public async Task CloneCdTocOnlyResolvesDataModeAndAudioTracks(int mode, OpticalTrackMode expectedMode)
    {
        var descriptor = new RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd.CloneCdDescriptorReader().Parse(
            """
            [CloneCD]
            Version=3
            [Disc]
            Sessions=1
            TocEntries=2
            [Session 1]
            PreGapMode=2
            [Entry 0]
            Session=1
            Point=0x01
            ADR=1
            Control=4
            TrackNo=0
            AMin=0
            ASec=0
            AFrame=0
            ALBA=-150
            Zero=0
            PMin=0
            PSec=2
            PFrame=0
            PLBA=0
            [Entry 1]
            Session=1
            Point=0x02
            ADR=1
            Control=0
            TrackNo=0
            AMin=0
            ASec=0
            AFrame=0
            ALBA=-150
            Zero=0
            PMin=0
            PSec=2
            PFrame=1
            PLBA=1
            """.Split('\n'));
        Assert.Empty(descriptor.Tracks);
        byte[] image = new byte[2 * 2352];
        image.AsSpan(1, 10).Fill(255);
        image[15] = (byte)mode;
        var readTracks = typeof(RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd.CloneCdReader)
            .GetMethod("ReadTrackDeclarationsAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        var tracks = await (Task<IReadOnlyList<CueTrackDeclaration>>)readTracks.Invoke(null,
            [descriptor, new CountingData(image), CancellationToken.None])!;
        Assert.Equal(2, tracks.Count);
        Assert.Equal(expectedMode, tracks[0].Mode);
        Assert.Equal(OpticalTrackMode.Audio, tracks[1].Mode);
        Assert.Equal(0, Assert.Single(tracks[0].Indexes).RelativeSector);
        Assert.Equal(1, Assert.Single(tracks[1].Indexes).RelativeSector);
    }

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

    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(16, false)]
    [InlineData(16, true)]
    [InlineData(96, false)]
    [InlineData(96, true)]
    public async Task SubchannelReadPreservesRecordedOnlySemanticsAndProvenance(int width, bool cached)
    {
        byte[] stored = Enumerable.Range(0, Math.Max(width * 2, 1)).Select(i => (byte)(i * 13 + 7)).ToArray();
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 10, 2, 2048, 0, 2048,
            new CountingData(new byte[4096]), 0,
            subchannelSource: width == 0 ? null : new CountingData(stored), subchannelBytesPerSector: width);
        var session = Create([track]);
        var wrapperType = RetroMediaLab.Emulation.EmulationSdk.MediaProcessing.GetType()
            .GetNestedType("OpticalDisc", BindingFlags.NonPublic)!;
        using var disc = (RetroMediaLab.Emulation.Interfaces.IEmulationOpticalDisc)Activator.CreateInstance(
            wrapperType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [session], null)!;
        if (cached) await disc.PrecacheAsync();
        byte[] expected = new byte[96];
        if (width == 96) stored.AsSpan(96, 96).CopyTo(expected);
        if (width == 16)
            for (int bit = 0; bit < 96; bit++) expected[bit] = (byte)(((stored[16 + bit / 8] >> (7 - bit % 8)) & 1) << 6);
        foreach (int length in new[] { 0, 1, 32, 96, 112 })
        {
            byte[] destination = Enumerable.Repeat((byte)0xCD, length).ToArray();
            disc.ReadSubchannel(11, destination);
            Assert.Equal(expected.AsSpan(0, Math.Min(96, length)).ToArray(), destination.AsSpan(0, Math.Min(96, length)).ToArray());
            Assert.All(destination.Skip(96), b => Assert.Equal(0, b));
        }
        var provenance = session.GetFrameSubchannelProvenance(0, 1);
        Assert.Equal(width == 96 ? OpticalSubchannelChannels.All : width == 16 ? OpticalSubchannelChannels.Q : OpticalSubchannelChannels.None, provenance.Recorded);
        Assert.Equal(width == 0 ? OpticalSubchannelChannels.Pq : OpticalSubchannelChannels.None, provenance.Reconstructed);
        Assert.Equal(OpticalSubchannelChannels.All & ~provenance.Available, provenance.Unavailable);
        var sdk = disc.GetFrameSubchannelProvenance(0, 1);
        Assert.Equal((byte)provenance.Recorded, (byte)sdk.Recorded);
        Assert.Equal((byte)provenance.Reconstructed, (byte)sdk.Reconstructed);
        Assert.Equal((byte)provenance.Available, (byte)sdk.Available);
        Assert.Equal((byte)provenance.Unavailable, (byte)sdk.Unavailable);
        byte[] frame = new byte[96];
        await disc.ReadFrameSubchannelAsync(0, 1, 161, frame);
        if (width > 0) Assert.Equal(expected, frame);
        else Assert.True(OpticalSubchannelQ.TryDecode(frame, new byte[12]));
        byte[] absent = Enumerable.Repeat((byte)0xCD, 96).ToArray();
        disc.ReadSubchannel(9, absent);
        Assert.All(absent, b => Assert.Equal(0, b));
        Assert.Equal(OpticalSubchannelChannels.Pq, session.GetFrameSubchannelProvenance(0, -1).Reconstructed);
        Assert.Equal(OpticalSubchannelChannels.Pq, session.GetFrameSubchannelProvenance(0, 2).Reconstructed);
        disc.Dispose();
        Assert.Throws<ObjectDisposedException>(() => session.GetFrameSubchannelProvenance(0, 0));
        Assert.Null(typeof(OpticalDiscSession).GetField("_playbackSubchannel", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 16)]
    [InlineData(0, 96)]
    [InlineData(16, 0)]
    [InlineData(16, 96)]
    [InlineData(96, 16)]
    [InlineData(96, 96)]
    public async Task PregapSourcesAndCachesAreIndependentOfProgramSubchannels(int mainWidth, int pregapWidth)
    {
        var mainData = new CountingData(new byte[2352 * 3]);
        byte[] main = Enumerable.Repeat((byte)0x39, Math.Max(mainWidth, 1)).ToArray();
        byte[] pregap = Enumerable.Repeat((byte)0xA6, Math.Max(pregapWidth * 2 + 11, 1)).ToArray();
        var mainSource = new CountingData(main);
        var pregapSource = new CountingData(pregap);
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Raw2352,
            2, 1, 2352, 16, 2048, mainData, 2352 * 2,
            subchannelSource: mainWidth == 0 ? null : mainSource, subchannelBytesPerSector: mainWidth,
            storedPregapSectors: 2, storedPregapSourceOffset: 0,
            pregapSubchannels: pregapWidth == 0 ? null : new OpticalSubchannelStorage(pregapSource, 11, 2, pregapWidth, pregapWidth));
        using var session = Create([track]);
        byte[][] before = new byte[3][];
        for (int relative = -2; relative <= 0; relative++)
        {
            byte[] frame = new byte[96];
            await session.ReadFrameSubchannelAsync(0, relative, (uint)(relative + 152), frame);
            before[relative + 2] = frame;
            int width = relative < 0 ? pregapWidth : mainWidth;
            var provenance = session.GetFrameSubchannelProvenance(0, relative);
            Assert.Equal(width == 96 ? OpticalSubchannelChannels.All : width == 16 ? OpticalSubchannelChannels.Q : OpticalSubchannelChannels.None, provenance.Recorded);
            Assert.Equal(width == 0 ? OpticalSubchannelChannels.Pq : OpticalSubchannelChannels.None, provenance.Reconstructed);
            if (width == 96) Assert.All(frame, b => Assert.Equal(relative < 0 ? 0xA6 : 0x39, b));
            else if (width == 16)
                for (int bit = 0; bit < 96; bit++) Assert.Equal((((relative < 0 ? 0xA6 : 0x39) >> (7 - bit % 8)) & 1) << 6, frame[bit]);
            else Assert.True(OpticalSubchannelQ.TryDecode(frame, new byte[12]));
        }
        await session.PrecacheAsync();
        int reads = mainData.Reads + mainSource.Reads + pregapSource.Reads;
        for (int relative = -2; relative <= 0; relative++)
        {
            byte[] frame = new byte[96];
            await session.ReadFrameSubchannelAsync(0, relative, (uint)(relative + 152), frame);
            Assert.Equal(before[relative + 2], frame);
            byte[] raw = new byte[2448];
            await session.ReadRawSectorAsync(0, relative, (uint)(relative + 152), raw);
            Assert.Equal(frame, raw[2352..]);
        }
        byte[] ordinary = new byte[96];
        session.ReadSubchannel(2, ordinary);
        if (mainWidth > 0) Assert.Equal(before[2], ordinary);
        else Assert.All(ordinary, b => Assert.Equal(0, b));
        Assert.Equal(reads, mainData.Reads + mainSource.Reads + pregapSource.Reads);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AudioPregapCrossingIndexOneUsesActualModeAndByteOrder(bool bigEndian, bool precache)
    {
        byte[] bytes = new byte[2352 * 2];
        for (int i = 0; i < 1176; i++)
        {
            if (bigEndian) BinaryPrimitives.WriteInt16BigEndian(bytes.AsSpan(i * 2), (short)(i - 600));
            else BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), (short)(i - 600));
        }
        bytes.AsSpan(2352).Fill(0x7F);
        var source = new CountingData(bytes);
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 1, 1, 2352, 0, 2048,
            source, 2352, storedPregapSectors: 1, storedPregapSourceOffset: 0, storedPregapMode: OpticalTrackMode.Audio);
        using var session = Create([track], bigEndian);
        if (precache) await session.PrecacheAsync();
        int reads = source.Reads;
        short[] output = Enumerable.Repeat((short)12345, 16).ToArray();
        Assert.Equal(8, session.ReadAudio(0, -2, output));
        for (int i = 0; i < 4; i++) Assert.Equal(1172 + i - 600, output[i]);
        Assert.All(output.Skip(4), value => Assert.Equal(0, value));
        if (precache) Assert.Equal(reads, source.Reads);
        byte[] raw = new byte[2352];
        await session.ReadRawSectorAsync(0, -1, 150, raw);
        Assert.Equal(-600, BinaryPrimitives.ReadInt16LittleEndian(raw));
        Assert.Equal(0, session.ReadAudio(0, 0, output));
        Assert.All(output, value => Assert.Equal(0, value));
    }

    [Fact]
    public async Task SyntheticAudioPregapAndStoredDataPregapRemainSilent()
    {
        var synthetic = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Audio, 1, 1, 2352, 0, 2352,
            new CountingData(Enumerable.Repeat((byte)0x7F, 2352).ToArray()), 0, pregapSectors: 1);
        using (var session = Create([synthetic]))
        {
            foreach (bool cached in new[] { false, true })
            {
                if (cached) await session.PrecacheAsync();
                short[] pcm = new short[4];
                session.ReadAudio(0, -1, pcm);
                Assert.Equal(new short[] { 0, 0, 0x7F7F, 0x7F7F }, pcm);
            }
        }
        var mixed = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Audio, 1, 1, 2352, 0, 2352,
            new CountingData(Enumerable.Repeat((byte)0x7F, 4704).ToArray()), 2352,
            storedPregapSectors: 1, storedPregapSourceOffset: 0, storedPregapMode: OpticalTrackMode.Mode1Raw2352);
        using var stored = Create([mixed]);
        foreach (bool cached in new[] { false, true })
        {
            if (cached) await stored.PrecacheAsync();
            short[] output = new short[4];
            stored.ReadAudio(0, -1, output);
            Assert.Equal(new short[] { 0, 0, 0x7F7F, 0x7F7F }, output);
        }
    }

    [Fact]
    public void PwConversionRoundTripPreservesAllSymbols()
    {
        var type = typeof(OpticalDiscSession).Assembly.GetType("RetroMediaLab.MediaEngine.Images.Reading.Optical.OpticalSubchannelPw")!;
        var deinterleave = type.GetMethod("Deinterleave", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<ConvertPw>();
        var interleave = type.GetMethod("Interleave", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<InterleavePw>();
        byte[] source = Enumerable.Range(0, 96).Select(i => (byte)(i * 37 + 11)).ToArray();
        byte[] separated = new byte[96], restored = new byte[96];
        deinterleave(source, separated);
        interleave(separated, 0, restored);
        Assert.Equal(source, restored);
        for (int symbol = 0; symbol < 96; symbol++)
            for (int channel = 0; channel < 8; channel++)
                Assert.Equal((source[symbol] >> (7 - channel)) & 1,
                    (separated[channel * 12 + symbol / 8] >> (7 - symbol % 8)) & 1);
        byte[] overlap = source.ToArray();
        deinterleave(overlap, overlap);
        Assert.Equal(separated, overlap);
    }
    private delegate void ConvertPw(ReadOnlySpan<byte> source, Span<byte> destination);
    private delegate void InterleavePw(ReadOnlySpan<byte> source, int offset, Span<byte> destination);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PregapResourcesAreReleasedOnceEvenWhenAnotherSourceFails(bool failMain)
    {
        var main = new DisposableOpticalData(4704, failMain);
        var pregap = new DisposableOpticalData(96, false);
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Raw2352, 1, 1, 2352, 16, 2048,
            main, 2352, subchannelSource: main, subchannelBytesPerSector: 96,
            storedPregapSectors: 1, storedPregapSourceOffset: 0,
            pregapSubchannels: new OpticalSubchannelStorage(pregap, 0, 1, 96, 96));
        var session = Create([track]);
        try
        {
            if (failMain) Assert.Throws<IOException>(session.Dispose);
            else session.Dispose();
            Assert.Equal(1, main.Disposals);
            Assert.Equal(1, pregap.Disposals);
        }
        finally { session.Dispose(); }
    }

    private sealed class DisposableOpticalData(int length, bool fail) : IMediaRandomAccessData, IDisposable
    {
        public long Length => length;
        public int Disposals { get; private set; }
        public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
        { destination.Span.Clear(); return ValueTask.CompletedTask; }
        public void Dispose()
        {
            Disposals++;
            if (fail) throw new IOException("Test disposal failure");
        }
    }

    [Theory]
    [InlineData(true, "RW_RAW", "NONE", "MODE1")]
    [InlineData(true, "NONE", "RW_RAW", "MODE1")]
    [InlineData(true, "RW", "RW", "MODE1")]
    [InlineData(true, "RW_RAW", "RW_RAW", "AUDIO")]
    [InlineData(false, "RW_RAW", "NONE", "MODE1")]
    public async Task ChdPregapMetadataSelectsIndependentMainAndSubchannelRanges(
        bool stored, string mainSub, string pregapSub, string pregapType)
    {
        byte[] raw = new byte[8 * 2448];
        for (int frame = 0; frame < 8; frame++) raw.AsSpan(frame * 2448, 2448).Fill((byte)(0x10 + frame));
        string metadata = $"TRACK:1 TYPE:MODE1 SUBTYPE:{mainSub} FRAMES:8 PREGAP:2 PGTYPE:{(stored ? "V" : "")}{pregapType} PGSUB:{pregapSub} POSTGAP:0";
        var source = new CountingData(raw);
        var tracks = CreateChdTracks([metadata], source, 8, false);
        var track = Assert.Single(tracks);
        Assert.Equal(2, track.FirstSector);
        Assert.Equal(stored ? 6 : 8, track.SectorCount);
        Assert.Equal(stored ? 2 : 0, track.StoredPregapSectors);
        Assert.Equal((stored ? 2 : 0) * 2448, track.SourceOffset);
        Assert.Equal(stored && pregapType == "AUDIO" ? OpticalTrackMode.Audio : OpticalTrackMode.Mode1Data2048, track.StoredPregapMode);
        using var session = Create(tracks.ToArray());
        byte[][] expected = new byte[2][];
        foreach (bool precached in new[] { false, true })
        {
            if (precached) await session.PrecacheAsync();
            int reads = source.Reads;
            for (int relative = -1; relative <= 0; relative++)
            {
                byte[] output = new byte[96];
                await session.ReadFrameSubchannelAsync(0, relative, (uint)(relative + 152), output);
                var provenance = session.GetFrameSubchannelProvenance(0, relative);
                bool recorded = relative < 0 ? stored && pregapSub != "NONE" : mainSub != "NONE";
                Assert.Equal(recorded ? OpticalSubchannelChannels.All : OpticalSubchannelChannels.None, provenance.Recorded);
                if (!precached) expected[relative + 1] = output;
                else Assert.Equal(expected[relative + 1], output);
                if (recorded)
                {
                    int frame = relative < 0 ? 1 : stored ? 2 : 0;
                    string representation = relative < 0 ? pregapSub : mainSub;
                    byte value = (byte)(0x10 + frame);
                    if (representation == "RW_RAW") Assert.All(output, b => Assert.Equal(value, b));
                    else for (int bit = 0; bit < 96; bit++)
                        Assert.Equal(((value >> (7 - bit % 8)) & 1) != 0 ? (byte)0xFF : (byte)0, output[bit]);
                }
                else Assert.True(OpticalSubchannelQ.TryDecode(output, new byte[12]));
            }
            if (precached) Assert.Equal(reads, source.Reads);
        }
    }

    [Fact]
    public void ChdGdRomPositionsAndPaddingRemainIndependentOfHunkAlignment()
    {
        string[] records =
        [
            "TRACK:1 TYPE:MODE1 SUBTYPE:NONE FRAMES:100 PAD:0 PREGAP:0 PGTYPE:NONE PGSUB:NONE POSTGAP:0",
            "TRACK:2 TYPE:AUDIO SUBTYPE:NONE FRAMES:44900 PAD:44898 PREGAP:0 PGTYPE:NONE PGSUB:NONE POSTGAP:0",
            "TRACK:3 TYPE:MODE1 SUBTYPE:NONE FRAMES:20 PAD:0 PREGAP:0 PGTYPE:NONE PGSUB:NONE POSTGAP:0"
        ];
        var tracks = CreateChdTracks(records, new ZeroOpticalData(45020L * 2448), 45020, true);
        Assert.Equal(new long[] { 0, 100, 45000 }, tracks.Select(t => t.FirstSector));
        Assert.Equal(new long[] { 100, 2, 20 }, tracks.Select(t => t.SectorCount));
        Assert.Equal(new long[] { 0, 100 * 2448L, 45000 * 2448L }, tracks.Select(t => t.SourceOffset));
    }

    private static IReadOnlyList<OpticalTrackDescriptor> CreateChdTracks(
        string[] records, IMediaRandomAccessData source, long frames, bool gdRom)
    {
        var reader = typeof(RetroMediaLab.MediaEngine.Images.Formats.Optical.Chd.ChdOpticalReader);
        var parse = reader.GetMethod("ParseTrackMetadata", BindingFlags.NonPublic | BindingFlags.Static)!;
        object first = parse.Invoke(null, [gdRom ? 0x43484744u : 0x43485432u, records[0]])!;
        Array metadata = Array.CreateInstance(first.GetType(), records.Length);
        for (int i = 0; i < records.Length; i++) metadata.SetValue(parse.Invoke(null, [gdRom ? 0x43484744u : 0x43485432u, records[i]]), i);
        var layoutType = reader.GetNestedType("ChdLayout", BindingFlags.NonPublic)!;
        var constructor = layoutType.GetConstructors().Single(c => c.GetParameters().Length == 9);
        object layout = constructor.Invoke([frames * 2448, 4 * 2448, 2448, Array.Empty<uint>(), metadata, false, false, 5, "none"]);
        return (IReadOnlyList<OpticalTrackDescriptor>)reader.GetMethod("CreateCdTracks", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [layout, source])!;
    }
    private sealed class ZeroOpticalData(long length) : IMediaRandomAccessData
    {
        public long Length => length;
        public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
        { destination.Span.Clear(); return ValueTask.CompletedTask; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AcquisitionCoreSeparatesMainAndRawPwWithoutChangingBinCue(bool truncated)
    {
        var drive = new AcquisitionDrive(truncated);
        var type = typeof(RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical.OpticalCdTrackAcquisition);
        var toc = type.GetNestedType("TocTrack", BindingFlags.NonPublic)!;
        Array tracks = Array.CreateInstance(toc, 2);
        tracks.SetValue(Activator.CreateInstance(toc, 1, 0u, true), 0);
        tracks.SetValue(Activator.CreateInstance(toc, 0xAA, 7u, true), 1);
        var copy = type.GetMethod("CopyCloneCdFramesAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        using var main = new MemoryStream();
        using var sub = new MemoryStream();
        Task pending = (Task)copy.Invoke(null, [drive, tracks, main, sub, CancellationToken.None])!;
        if (truncated)
        {
            await Assert.ThrowsAsync<EndOfStreamException>(() => pending);
            Assert.Equal(0, main.Length);
            Assert.Equal(0, sub.Length);
        }
        else
        {
            await pending;
            Assert.Equal(new byte[] { 6, 1 }, drive.Counts);
            Assert.Equal(7 * 2352, main.Length);
            Assert.Equal(7 * 96, sub.Length);
            for (int sector = 0; sector < 7; sector++)
            {
                Assert.All(main.ToArray().Skip(sector * 2352).Take(2352), b => Assert.Equal(0x10 + sector, b));
                for (int channel = 0; channel < 8; channel++)
                    Assert.All(sub.ToArray().Skip(sector * 96 + channel * 12).Take(12),
                        b => Assert.Equal(((0x80 + sector) & (0x80 >> channel)) != 0 ? 0xFF : 0, b));
            }
        }
    }

    private sealed class AcquisitionDrive(bool truncated) : RetroMediaLab.MediaEngine.Interfaces.IOpticalCdTrackReader
    {
        public List<byte> Counts { get; } = [];
        public byte[] ReadTableOfContents() => throw new InvalidOperationException();
        public byte[] ReadRawCdSectors(uint firstBlock, byte blockCount, bool audio) => throw new InvalidOperationException();
        public byte[] ReadRawCdSectorsWithSubchannels(uint firstBlock, byte blockCount, bool audio)
        {
            throw new InvalidOperationException("CloneCD must use the type-independent frame read.");
        }
        public byte[] ReadRawCdFrames(uint firstBlock, byte blockCount)
        {
            Counts.Add(blockCount);
            byte[] frames = new byte[blockCount * 2448];
            for (int i = 0; i < blockCount; i++)
            {
                frames.AsSpan(i * 2448, 2352).Fill((byte)(0x10 + firstBlock + i));
                frames.AsSpan(i * 2448 + 2352, 96).Fill((byte)(0x80 + firstBlock + i));
            }
            return truncated ? frames[..^1] : frames;
        }
    }

    [Fact]
    public async Task CloneCdDescriptorWriterRoundTripsItsReaderContracts()
    {
        var entry = new CloneCdTocEntry(0, 1, 1, 1, 4, 0, 0, 0, 0, -150, 0, 0, 2, 0, 0);
        var track = new CueTrackDeclaration(1, OpticalTrackMode.Mode1Raw2352,
            Enumerable.Range(0, 100).Select(i => new OpticalTrackIndex(i, i * 150)).ToArray(),
            flags: ["DCP"], isrc: "TEST00000001");
        var descriptor = new CloneCdDescriptor(3, 1, "1234567890123", [entry, entry with { EntryNumber = 1, Point = 0xA0 }, entry with { EntryNumber = 2, Point = 0xA1 }, entry with { EntryNumber = 3, Point = 0xA2 }], [track],
            new Dictionary<int, IReadOnlyDictionary<string, int>> { [1] = new Dictionary<string, int> { ["PreGapMode"] = 2, ["PreGapSubC"] = 1 } });
        using var stream = new MemoryStream();
        await new RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd.CloneCdDescriptorWriter().WriteAsync(descriptor, stream);
        Assert.True(stream.CanWrite);
        var restored = new RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd.CloneCdDescriptorReader()
            .Parse(System.Text.Encoding.UTF8.GetString(stream.ToArray()).Split(["\r\n", "\n"], StringSplitOptions.None));
        Assert.Equal(descriptor.Version, restored.Version);
        Assert.Equal(descriptor.CatalogNumber, restored.CatalogNumber);
        Assert.Equal(descriptor.TocEntries, restored.TocEntries);
        var parsed = Assert.Single(restored.Tracks);
        Assert.Equal(track.Mode, parsed.Mode);
        Assert.Equal(track.Indexes, parsed.Indexes);
        Assert.Equal(track.Isrc, parsed.Isrc);
        Assert.Equal(track.Flags, parsed.Flags);
        Assert.Equal(2, restored.Sessions[1]["PreGapMode"]);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task CloneCdWriterRejectsUnsupportedDiscData(int scrambled, int cdText)
    {
        var descriptor = new CloneCdDescriptor(3, 1, null,
            [new CloneCdTocEntry(0, 1, 1, 1, 4, 0, 0, 0, 0, -150, 0, 0, 2, 0, 0)],
            [new CueTrackDeclaration(1, OpticalTrackMode.Mode1Raw2352, [new OpticalTrackIndex(1, 0)])],
            new Dictionary<int, IReadOnlyDictionary<string, int>> { [1] = new Dictionary<string, int>() },
            scrambled, cdText);
        using var output = new MemoryStream();
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            new RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd.CloneCdDescriptorWriter().WriteAsync(descriptor, output));
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public async Task CloneCdWriterHonorsCancellationBeforeWriting()
    {
        var descriptor = new CloneCdDescriptor(3, 1, null,
            [new CloneCdTocEntry(0, 1, 1, 1, 4, 0, 0, 0, 0, -150, 0, 0, 2, 0, 0)],
            [new CueTrackDeclaration(1, OpticalTrackMode.Mode1Raw2352, [new OpticalTrackIndex(1, 0)])],
            new Dictionary<int, IReadOnlyDictionary<string, int>> { [1] = new Dictionary<string, int>() });
        using var output = new MemoryStream();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd.CloneCdDescriptorWriter().WriteAsync(descriptor, output, new CancellationToken(true)));
        Assert.Equal(0, output.Length);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PlaybackFindsStoredPregapWithoutExtendingThePreviousProgram(bool precache, bool mainSubchannels)
    {
        byte[] pw = Enumerable.Repeat((byte)0xD5, 150 * 96).ToArray();
        var first = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Audio, 0, 850, 2352, 0, 2352,
            new CountingData(new byte[850 * 2352]), 0);
        var second = new OpticalTrackDescriptor(1, 2, OpticalTrackMode.Audio, 1000, 1, 2352, 0, 2352,
            new CountingData(new byte[151 * 2352]), 150 * 2352,
            subchannelSource: mainSubchannels ? new CountingData(new byte[96]) : null,
            subchannelBytesPerSector: mainSubchannels ? 96 : 0,
            storedPregapSectors: 150, storedPregapSourceOffset: 0,
            pregapSubchannels: new OpticalSubchannelStorage(new CountingData(pw), 0, 150, 96, 96));
        using var session = Create([first, second]);
        if (precache) await session.PrecacheAsync();
        Assert.Equal(0, session.FindTrack(849));
        Assert.Equal(-1, session.FindTrack(850));
        Assert.Equal(1, session.FindStoredTrack(850));
        Assert.Equal(1, session.FindStoredTrack(999));
        Assert.Equal(1, session.FindTrack(1000));
        byte[] actual = new byte[96];
        session.ReadSubchannel(999, actual);
        Assert.All(actual, value => Assert.Equal(0xD5, value));
    }

    private delegate CloneCdTocEntry[] ParseFullToc(ReadOnlySpan<byte> toc);
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void FullTocPreservesBinaryFieldsAndRejectsInconsistentLayouts(int defect)
    {
        var type = typeof(RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical.OpticalCdTrackAcquisition);
        var parse = type.GetMethod("ParseFullToc", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<ParseFullToc>();
        byte[] raw = [0, 46, 1, 1,
            1, 0x14, 0, 0xA0, 0, 0, 0, 0, 1, 0x20, 0,
            1, 0x14, 0, 0xA1, 0, 0, 0, 0, 1, 0, 0,
            1, 0x14, 0, 0xA2, 0, 0, 0, 0, 0, 2, 7,
            1, 0x14, 0, 1, 0, 0, 0, 0, 0, 2, 0];
        if (defect == 1) raw[1]--;
        if (defect == 2) raw = [.. raw, 0];
        if (defect == 3) raw[4] = 2;
        if (defect is 1 or 2) { Assert.Throws<InvalidDataException>(() => parse(raw)); return; }
        if (defect == 3) { Assert.Throws<NotSupportedException>(() => parse(raw)); return; }
        var entries = parse(raw);
        Assert.Equal(0x20, entries[0].PointSecond);
        Assert.Equal(0xA0, entries[0].Point);
        var toc = type.GetNestedType("TocTrack", BindingFlags.NonPublic)!;
        Array tracks = Array.CreateInstance(toc, 2);
        tracks.SetValue(Activator.CreateInstance(toc, 1, 0u, false), 0);
        tracks.SetValue(Activator.CreateInstance(toc, 0xAA, 7u, false), 1);
        if (defect == 4) entries[3] = entries[3] with { PointLba = 1 };
        if (defect == 5) entries[0] = entries[0] with { PointMinute = 2 };
        if (defect == 6) entries[2] = entries[2] with { PointLba = 8 };
        var validate = type.GetMethod("ValidateFullToc", BindingFlags.NonPublic | BindingFlags.Static)!;
        if (defect == 0) validate.Invoke(null, [tracks, entries]);
        else Assert.IsType<InvalidDataException>(Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, [tracks, entries])).InnerException);
    }

    private delegate void CollectIndex(uint lba, ReadOnlySpan<byte> pw, Dictionary<int, SortedDictionary<int, long>> indexes);

    [Fact]
    public void AcquisitionIndexCollectorAcceptsOnlyValidPositionQAndKeepsTocIndexOne()
    {
        var type = typeof(RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical.OpticalCdTrackAcquisition);
        var collect = type.GetMethod("CollectTrackIndex", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<CollectIndex>();
        var recorded = new Dictionary<int, SortedDictionary<int, long>>();
        foreach (var sample in new[] { (0, 123u, 1, false), (1, 124u, 1, false), (2, 201u, 1, false), (99, 299u, 1, false), (3, 202u, 1, true), (4, 203u, 2, false), (5, 204u, 1, false) })
        {
            byte[] q = new byte[12], pw = new byte[96];
            q[0] = (byte)(0x40 | sample.Item3); q[1] = 2;
            q[2] = (byte)((sample.Item1 / 10 << 4) | sample.Item1 % 10);
            uint absolute = sample.Item2 + 150 + (sample.Item1 == 5 ? 1u : 0u);
            q[7] = Bcd(absolute / 4500); q[8] = Bcd(absolute / 75 % 60); q[9] = Bcd(absolute % 75);
            BinaryPrimitives.WriteUInt16BigEndian(q.AsSpan(10), OpticalSubchannelQ.ComputeChecksum(q.AsSpan(0, 10)));
            for (int bit = 0; bit < 96; bit++) pw[bit] = (byte)((bit & 0xBF) | (((q[bit / 8] >> (7 - bit % 8)) & 1) << 6));
            if (sample.Item4) pw[0] ^= 0x40;
            byte[] original = pw.ToArray();
            collect(sample.Item2, pw, recorded);
            Assert.Equal(original, pw);
        }
        static byte Bcd(uint value) => (byte)((value / 10 << 4) | value % 10);
        var indexes = (OpticalTrackIndex[])type.GetMethod("ResolveTrackIndexes", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [2, 200u, recorded])!;
        Assert.Equal(new[] { new OpticalTrackIndex(0, 123), new OpticalTrackIndex(1, 200), new OpticalTrackIndex(2, 201), new OpticalTrackIndex(99, 299) }, indexes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AsyncPregapRawReadUsesItsOwnModeAndPropagatesFailures(bool fail)
    {
        byte[] bytes = new byte[4896];
        bytes.AsSpan(8, 2048).Fill(0x5A);
        var source = new DeferredOpticalData(bytes, fail);
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Audio, 1, 1, 2448, 0, 2352,
            source, 2448, storedPregapSectors: 1, storedPregapSourceOffset: 0,
            storedPregapMode: OpticalTrackMode.Mode1Data2048, storedPregapUserDataOffset: 8);
        using var session = Create([track]);
        byte[] raw = new byte[2352];
        Task pending = session.ReadRawSectorAsync(0, -1, 149, raw).AsTask();
        Assert.False(pending.IsCompleted);
        source.Release();
        if (fail) await Assert.ThrowsAsync<IOException>(() => pending);
        else
        {
            await pending;
            Assert.Equal(1, raw[15]);
            Assert.All(raw.Skip(16).Take(2048), value => Assert.Equal(0x5A, value));
            var integrity = OpticalSectorIntegrity.Analyze(OpticalTrackMode.Mode1Raw2352, raw);
            Assert.True(integrity.EdcValid);
            Assert.True(integrity.EccValid);
        }
    }

    private sealed class DeferredOpticalData(byte[] bytes, bool fail) : IMediaRandomAccessData
    {
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public long Length => bytes.Length;
        public void Release() => _ready.SetResult();
        public async ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
        {
            await _ready.Task.WaitAsync(cancellationToken);
            if (fail) throw new IOException("Test asynchronous read failure");
            bytes.AsMemory((int)offset, destination.Length).CopyTo(destination);
        }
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
