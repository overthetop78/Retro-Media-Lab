using System.IO;
using System.Reflection;
using System.Buffers.Binary;
using System.Text;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using RetroMediaLab.MediaFileSystems.Interfaces;
namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

public sealed class OpticalCdTextTests
{
    private static byte[] Data(byte type, byte position)
        => [type, 0x82, 0xFF, position, 0, 0xFF, 0x81, 0x40, 4, 5, 6, 7, 8, 9, 10, 11];
    private static CloneCdDescriptor Descriptor(IReadOnlyList<OpticalCdTextPack>? packs = null)
        => new(3, 1, null,
            [new CloneCdTocEntry(0, 1, 1, 1, 4, 0, 0, 0, 0, -150, 0, 0, 2, 0, 0)],
            [new CueTrackDeclaration(1, OpticalTrackMode.Mode1Raw2352, [new OpticalTrackIndex(1, 0)])],
            new Dictionary<int, IReadOnlyDictionary<string, int>> { [1] = new Dictionary<string, int>() },
            cdTextLength: (packs?.Count ?? 0) * 18, cdTextPacks: packs);
    private static string[] Lines(MemoryStream stream)
        => Encoding.UTF8.GetString(stream.ToArray()).Split(["\r\n", "\n"], StringSplitOptions.None);

    [Fact]
    public async Task CloneCdKeepsAllSixteenBytesEvenWhenTheSourceChecksumIsInvalid()
    {
        using var output = new MemoryStream();
        var descriptor = Descriptor([new OpticalCdTextPack(Data(0x80, 0), 1)]);
        await new CloneCdDescriptorWriter().WriteAsync(descriptor, output);
        var restored = new CloneCdDescriptorReader().Parse(Lines(output));
        var pack = Assert.Single(restored.CdTextPacks);
        Assert.Equal(descriptor.CdTextPacks[0].BinaryData.ToArray(), pack.BinaryData.ToArray());
        Assert.Null(pack.RecordedChecksum);
    }

    [Fact]
    public void PackKeepsOriginalBytesAndHeaderFlags()
    {
        byte[] bytes = Data(0x8B, 0xB7);
        var pack = new OpticalCdTextPack(bytes, 0x1234);
        bytes[4] = 77;
        Assert.Equal(0x8B, pack.Type); Assert.Equal(2, pack.TrackNumber);
        Assert.True(pack.ExtendedTrackNumber); Assert.True(pack.DoubleByte);
        Assert.Equal(3, pack.BlockNumber); Assert.Equal(7, pack.CharacterPosition);
        Assert.Equal(255, pack.Sequence); Assert.Equal((ushort?)0x1234, pack.RecordedChecksum);
        Assert.Equal(0, pack.Payload.Span[0]); Assert.Equal(12, pack.Payload.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CloneCdRoundTripPreservesAllSixteenBytesAndBlockOrder(bool withPacks)
    {
        OpticalCdTextPack[] packs = withPacks
            ? [new(Data(0x8B, 0xB7)), new(Data(0x8F, 0x10))] : [];
        using var stream = new MemoryStream();
        await new CloneCdDescriptorWriter().WriteAsync(Descriptor(packs), stream);
        var restored = new CloneCdDescriptorReader().Parse(Lines(stream));
        Assert.Equal(packs.Length * 18, restored.CdTextLength);
        Assert.Equal(packs.Length, restored.CdTextPacks.Count);
        for (int i = 0; i < packs.Length; i++)
        {
            Assert.Equal(packs[i].BinaryData.ToArray(), restored.CdTextPacks[i].BinaryData.ToArray());
            Assert.Null(restored.CdTextPacks[i].RecordedChecksum);
            Assert.Equal(packs[i].BlockNumber, restored.CdTextPacks[i].BlockNumber);
        }
        using var second = new MemoryStream();
        await new CloneCdDescriptorWriter().WriteAsync(restored, second);
        Assert.Equal(stream.ToArray(), second.ToArray());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task CloneCdRejectsMalformedPackStorage(int defect)
    {
        using var stream = new MemoryStream();
        await new CloneCdDescriptorWriter().WriteAsync(Descriptor([new(Data(0x80, 0))]), stream);
        string text = Encoding.UTF8.GetString(stream.ToArray());
        text = defect switch
        {
            0 => text.Replace("CDTextLength=18", "CDTextLength=16"),
            1 => text.Replace("Entries=1", "Entries=2"),
            2 => text.Replace("Entry 0=80", "Entry 0=GG"),
            _ => text.Replace(" 0b\r\n", "\r\n")
        };
        Assert.Throws<InvalidDataException>(() => new CloneCdDescriptorReader().Parse(text.Split("\r\n")));
    }

    [Fact]
    public void MmcPacksKeepRecordedChecksumEvenWhenInvalid()
    {
        byte[] response = new byte[42]; // 40 declared bytes, 2 transport padding bytes.
        BinaryPrimitives.WriteUInt16BigEndian(response, 38);
        Data(0x80, 0).CopyTo(response, 4);
        response[20] = 0x12; response[21] = 0x34;
        Data(0x8C, 0x91).CopyTo(response, 22);
        response[38] = 0xFF; response[39] = 0xFF;
        var packs = OpticalCdTextReader.ParseMmcResponse(response);
        Assert.Equal(2, packs.Count); Assert.Equal((ushort?)0x1234, packs[0].RecordedChecksum);
        Assert.Equal((ushort?)0xFFFF, packs[1].RecordedChecksum); Assert.Equal(0x8C, packs[1].Type);
        Assert.Equal(Data(0x80, 0), packs[0].BinaryData.ToArray());
        Assert.Equal(Data(0x8C, 0x91), packs[1].BinaryData.ToArray());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void MmcRejectsMalformedResponses(int defect)
    {
        byte[] bytes = defect == 0 ? new byte[3] : defect == 3 ? new byte[4 + 2049 * 18] : new byte[22];
        if (defect != 0) BinaryPrimitives.WriteUInt16BigEndian(bytes, (ushort)(bytes.Length - 2));
        if (defect == 1) bytes[1] = 21; // Declares more bytes than supplied.
        if (defect == 2) bytes[1] = 19; // Incomplete pack within declared length.
        Assert.Throws<InvalidDataException>(() => OpticalCdTextReader.ParseMmcResponse(bytes));
    }

    [Fact]
    public async Task BindingPreservesNoncontiguousPregapAndIndependentSubchannelMechanics()
    {
        var drive = new Drive();
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Raw2352, 100, 1, 2352, 16, 2048,
            new Bytes(10000), 0, subchannelSource: new Bytes(192), subchannelSourceOffset: 96, subchannelBytesPerSector: 96,
            storedPregapSectors: 2, storedPregapSourceOffset: 5000,
            pregapSubchannels: new OpticalSubchannelStorage(new Bytes(208), 16, 2, 16, 96),
            storedPregapMode: OpticalTrackMode.Audio, storedPregapUserDataOffset: 8);
        var packs = new[] { new OpticalCdTextPack(Data(0x80, 0)) };
        var image = new OpticalMediaImageRepresentation(null, [track], cdTextPacks: packs);
        var document = MediaImageDocument.CreateUnexplored(new MediaSourceDescriptor("memory", []) { Drive = drive },
            "clonecd", MediaKind.Optical, image, [], new Dictionary<string, string>());
        var bound = (OpticalMediaImageRepresentation)document.Representation;
        var actual = Assert.Single(bound.Tracks!);
        Assert.Same(packs[0], Assert.Single(bound.CdTextPacks));
        Assert.Equal(OpticalTrackMode.Audio, actual.StoredPregapMode);
        Assert.Equal(8, actual.StoredPregapUserDataOffset); Assert.Equal(5000, actual.StoredPregapSourceOffset);
        Assert.NotNull(actual.PregapSubchannels);
        await actual.DataSource.ReadExactlyAsync(7351, new byte[2]);
        Assert.Equal(new long[] { 98, 99 }, drive.Positions);
        drive.Positions.Clear();
        await actual.PregapSubchannels!.Source.ReadExactlyAsync(112, new byte[16]);
        Assert.Equal(new long[] { 99 }, drive.Positions); Assert.Equal(3, drive.Ends);
        using var session = (OpticalDiscSession)typeof(OpticalDiscSession).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(MediaImageDocument)], null)!.Invoke([document]);
        Assert.Same(packs[0], Assert.Single(session.CdTextPacks));
        session.Dispose();
        Assert.Throws<ObjectDisposedException>(() => session.CdTextPacks);
    }

    [Fact]
    public void AtomicWriterRejectsNullCallbacksBeforeCreatingFiles()
    {
        var writer = typeof(OpticalDiscSession).Assembly.GetType("RetroMediaLab.MediaEngine.Images.Writing.AtomicMediaFileSetWriter")!;
        var files = new Dictionary<string, Func<Stream, CancellationToken, Task>> { ["unused"] = null! };
        var error = Assert.Throws<TargetInvocationException>(() => writer.GetMethod("WriteAsync")!.Invoke(null,
            [files, CancellationToken.None, true, null]));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }

    private sealed class Bytes(int length) : IMediaRandomAccessData
    {
        public long Length => length;
        public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
        { destination.Span.Fill(0x31); return ValueTask.CompletedTask; }
    }
    private sealed class Drive : IMediaDriveMechanics
    {
        public readonly List<long> Positions = [];
        public int Ends;
        public MediaDriveState State => default;
        public bool HasPendingAudio => false;
        public bool IsInUse => false;
        public void BeginOperation() { } public void EndOperation() { }
        public void Configure(string? profile, double volumePercent, bool soundEnabled) { }
        public void SetTapeOperation(string operation) { } public void Insert() { } public void Eject() { }
        public void SetMotor(bool running) { } public void SetActivity(bool reading, bool writing) { }
        public void Seek(MediaDrivePosition position) { } public void Advance(MediaDrivePosition position) { }
        public void BeginRead(MediaDrivePosition position) => Positions.Add(position.LogicalBlock);
        public void BeginWrite(MediaDrivePosition position) => Positions.Add(position.LogicalBlock);
        public void EndAccess() => Ends++;
        public short[] RenderAudio(int sampleRate, int sampleCount) => [];
        public void Reset() { }
    }
}
