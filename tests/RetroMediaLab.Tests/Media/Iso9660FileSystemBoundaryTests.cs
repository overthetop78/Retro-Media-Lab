using System.Buffers.Binary;
using System.Text;
using System.IO;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaFileSystems;
using RetroMediaLab.MediaFileSystems.Contracts;
using RetroMediaLab.MediaFileSystems.FileSystems.Iso9660;
using RetroMediaLab.MediaAnalysis.Constants;
using RetroMediaLab.MediaAnalysis.Enums;
using RetroMediaLab.App.Functions.Explorer;
using RetroMediaLab.App.Enums.Explorer;

namespace RetroMediaLab.Tests.Media;

public sealed class Iso9660FileSystemBoundaryTests
{
    [Fact]
    public async Task ReadsCatalogAndFileThroughDecodedOpticalTrack()
    {
        const int sectorSize = 2_048;
        var bytes = new byte[32 * sectorSize];
        var descriptor = bytes.AsSpan(16 * sectorSize, sectorSize);
        descriptor[0] = 1;
        "CD001"u8.CopyTo(descriptor[1..]);
        descriptor[6] = 1;
        "TEST"u8.CopyTo(descriptor[40..]);
        WriteBothEndian32(descriptor[80..], 32);
        WriteBothEndian16(descriptor[128..], sectorSize);
        WriteRecord(descriptor[156..], 20, sectorSize, 2, [0]);

        var directory = bytes.AsSpan(20 * sectorSize, sectorSize);
        WriteRecord(directory, 20, sectorSize, 2, [0]);
        var fileName = Encoding.ASCII.GetBytes("HELLO.TXT;1");
        WriteRecord(directory[34..], 21, 5, 0, fileName);
        "HELLO"u8.CopyTo(bytes.AsSpan(21 * sectorSize));

        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 0, 32, sectorSize, 0, sectorSize, new MemoryRandomAccessData(bytes), 0);
        var representation = new OpticalMediaImageRepresentation(bytes.Length, [track]);
        var volume = new MediaVolumeDescriptor(0, bytes.Length, "optical-track", sessionNumber: 1, trackNumber: 1);
        var document = new MediaImageDocument(new MediaSourceDescriptor("memory.iso", []), "optical.iso", MediaKind.Optical, representation, [volume], [], new Dictionary<string, string>());
        var reader = new Iso9660FileSystemReader();

        Assert.True(reader.CanRead(document, volume));
        var result = reader.Read(document, volume);
        Assert.Equal("TEST", result.Name);
        var entry = Assert.Single(result.Entries);
        Assert.Equal("HELLO.TXT", entry.Name);
        Assert.Equal(RetroMediaLab.MediaFileSystems.FileSystemEntryKind.File, entry.Kind);
        Assert.Equal("HELLO", Encoding.ASCII.GetString(entry.Content!.ToArray()));

        var fileSystemsExplorer = new RetroMediaLab.MediaFileSystems.Exploration.MediaExplorer([reader], new RetroMediaLab.MediaFileSystems.Exploration.MediaVolumeDetectorRegistry([]));
        var analyzed = await fileSystemsExplorer.ExploreAsync(document);
        var analyzedEntry = Assert.Single(Assert.Single(analyzed.ExploredVolumes).AnalyzedEntries);
        Assert.Equal("HELLO.TXT", analyzedEntry.Name);
        Assert.Equal(MediaContentCategory.Text.ToString(), analyzedEntry.Analysis?.CategoryId);
        Assert.Equal(MediaContentIconIds.Text, analyzedEntry.Analysis?.IconId);
        Assert.Equal("Explorer.Type.Text", analyzedEntry.Analysis?.TypeResourceKey);
        var engineResult = new RetroMediaLab.MediaEngine.Images.Reading.MediaExplorer(fileSystemsExplorer).Explore(document);
        var engineVolume = Assert.Single(engineResult.Volumes);
        var engineEntry = Assert.Single(engineVolume.FileSystem!.Entries);
        Assert.Equal("HELLO.TXT", engineEntry.Name);
        Assert.Equal("HELLO", Encoding.ASCII.GetString(engineEntry.Content!.ToArray()));
        Assert.Equal("Text", engineEntry.Analysis?.CategoryId);
        Assert.Equal("text", engineEntry.Analysis?.IconId);
        Assert.Equal("Explorer.Type.Text", engineEntry.Analysis?.TypeResourceKey);
        var presentation = ExplorerFilePresentation.DefinitionFor(engineEntry);
        Assert.Equal(ExplorerFileCategory.Text, presentation.Category);
        Assert.Equal(ExplorerIconCategory.Text, presentation.IconCategory);
        Assert.Equal("Explorer.Type.Text", presentation.TypeResourceKey);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45000)]
    public async Task ReadsAndExportsGdRomFileFromAnotherHighDensityTrack(uint extentBase)
    {
        const int sectorSize = 2048;
        const int highDensityStart = 45000;
        const int fileTrackOffset = 1200;
        var catalog = new byte[24 * sectorSize];
        var descriptor = catalog.AsSpan(16 * sectorSize, sectorSize);
        descriptor[0] = 1;
        "CD001"u8.CopyTo(descriptor[1..]);
        descriptor[6] = 1;
        "HIGH DENSITY"u8.CopyTo(descriptor[40..]);
        WriteBothEndian32(descriptor[80..], extentBase + fileTrackOffset + 1);
        WriteBothEndian16(descriptor[128..], sectorSize);
        WriteRecord(descriptor[156..], extentBase + 20, sectorSize, 2, [0]);
        var directory = catalog.AsSpan(20 * sectorSize, sectorSize);
        WriteRecord(directory, extentBase + 20, sectorSize, 2, [0]);
        WriteRecord(directory[34..], extentBase + 21, sectorSize, 2, "GAME"u8);
        var subDirectory = catalog.AsSpan(21 * sectorSize, sectorSize);
        WriteRecord(subDirectory, extentBase + 21, sectorSize, 2, [0]);
        WriteRecord(subDirectory[34..], extentBase + 20, sectorSize, 2, [1]);
        WriteRecord(subDirectory[68..], extentBase + fileTrackOffset, 4, 0, "DATA.BIN;1"u8);

        var fileSector = new byte[sectorSize];
        "SEGA"u8.CopyTo(fileSector);
        var track3 = new OpticalTrackDescriptor(2, 3, OpticalTrackMode.Mode1Data2048, highDensityStart, 24,
            sectorSize, 0, sectorSize, new MemoryRandomAccessData(catalog), 0);
        var track5 = new OpticalTrackDescriptor(2, 5, OpticalTrackMode.Mode1Data2048, highDensityStart + fileTrackOffset, 1,
            sectorSize, 0, sectorSize, new MemoryRandomAccessData(fileSector), 0);
        var representation = new OpticalMediaImageRepresentation(catalog.Length + fileSector.Length, [track3, track5]);
        var volume = new MediaVolumeDescriptor(highDensityStart * sectorSize, catalog.Length, "optical-track", sessionNumber: 2, trackNumber: 3);
        var document = new MediaImageDocument(new MediaSourceDescriptor("memory.gdi", []),
            RetroMediaLab.MediaEngine.Constants.OpticalImageFormatIds.Gdi, MediaKind.Optical, representation, [volume], [], new Dictionary<string, string>());

        var reader = new Iso9660FileSystemReader();
        Assert.True(reader.CanRead(document, volume));
        var entry = Assert.Single(Assert.Single(reader.Read(document, volume).Entries).Children);
        Assert.Equal("DATA.BIN", entry.Name);
        Assert.Equal("SEGA", Encoding.ASCII.GetString(entry.Content!.ToArray()));

        var converter = new RetroMediaLab.MediaEngine.Images.Conversion.Optical.GdRomIsoRepresentationConverter();
        const string isoFormat = RetroMediaLab.MediaEngine.Constants.OpticalImageFormatIds.Iso;
        Assert.True(converter.CanConvert(document, isoFormat, MediaRepresentationKind.OpticalTracks));
        var destinations = RetroMediaLab.MediaEngine.MediaEngineComposition.CreateDefault().ConversionService.GetAvailableDestinations(document);
        Assert.Contains(destinations, destination => destination.FormatId == isoFormat && destination.Extension == ".iso");
        var exported = await converter.ConvertAsync(document, isoFormat, MediaRepresentationKind.OpticalTracks, new Dictionary<string, string>());
        Assert.Single(exported.Losses);
        var capture = new IsoCapture();
        var writer = new RetroMediaLab.MediaEngine.Images.Formats.Optical.Iso.IsoWriter(capture);
        Assert.True(writer.CanWrite(exported.Document, isoFormat, ".iso"));
        Assert.Equal("exported.iso", Assert.Single(await writer.WriteAsync(exported.Document, "exported.iso", isoFormat)));

        var outputTrack = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 0,
            capture.Bytes.Length / sectorSize, sectorSize, 0, sectorSize, new MemoryRandomAccessData(capture.Bytes), 0);
        var outputVolume = new MediaVolumeDescriptor(0, outputTrack.DataSource.Length, "optical-track", sessionNumber: 1, trackNumber: 1);
        var output = new MediaImageDocument(exported.Document.Source, isoFormat, MediaKind.Optical,
            new OpticalMediaImageRepresentation(capture.Bytes.Length, [outputTrack]), [outputVolume], [], new Dictionary<string, string>());
        var outputCatalog = reader.Read(output, outputVolume);
        Assert.Equal("HIGH DENSITY", outputCatalog.Name);
        var outputDirectory = Assert.Single(outputCatalog.Entries);
        Assert.Equal("GAME", outputDirectory.Name);
        var outputFile = Assert.Single(outputDirectory.Children);
        Assert.Equal("DATA.BIN", outputFile.Name);
        Assert.Equal("SEGA", Encoding.ASCII.GetString(outputFile.Content!.ToArray()));

        var primary = await outputTrack.ReadUserDataAsync(16);
        var tableLittle = await outputTrack.ReadUserDataAsync(BinaryPrimitives.ReadUInt32LittleEndian(primary.AsSpan(140)));
        var tableBig = await outputTrack.ReadUserDataAsync(BinaryPrimitives.ReadUInt32BigEndian(primary.AsSpan(148)));
        Assert.Equal(22u, BinaryPrimitives.ReadUInt32LittleEndian(primary.AsSpan(132)));
        Assert.Equal("GAME", Encoding.ASCII.GetString(tableLittle.AsSpan(18, 4)));
        Assert.Equal("GAME", Encoding.ASCII.GetString(tableBig.AsSpan(18, 4)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16BigEndian(tableBig.AsSpan(16)));
        Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(tableLittle.AsSpan(12)),
            BinaryPrimitives.ReadUInt32BigEndian(tableBig.AsSpan(12)));
    }

    private sealed class IsoCapture : IAtomicImageFileWriter
    {
        public byte[] Bytes { get; private set; } = [];

        public async Task WriteAsync(string path, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken = default)
        {
            using var stream = new MemoryStream();
            await write(stream, cancellationToken);
            Bytes = stream.ToArray();
        }
    }

    private static void WriteRecord(Span<byte> destination, uint extent, uint length, byte flags, ReadOnlySpan<byte> name)
    {
        destination[0] = checked((byte)(33 + name.Length + (name.Length % 2 == 0 ? 1 : 0)));
        WriteBothEndian32(destination[2..], extent);
        WriteBothEndian32(destination[10..], length);
        destination[25] = flags;
        destination[32] = checked((byte)name.Length);
        name.CopyTo(destination[33..]);
    }

    private static void WriteBothEndian16(Span<byte> destination, ushort value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(destination, value);
        BinaryPrimitives.WriteUInt16BigEndian(destination[2..], value);
    }

    private static void WriteBothEndian32(Span<byte> destination, uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(destination, value);
        BinaryPrimitives.WriteUInt32BigEndian(destination[4..], value);
    }
}
