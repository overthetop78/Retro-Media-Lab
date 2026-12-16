using System.IO;
using System.Reflection;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Interfaces.Conversion;
using RetroMediaLab.MediaEngine.Interfaces.Writing;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.Iso;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.Gdi;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;
using RetroMediaLab.MediaFileSystems.Interfaces;
namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

public sealed class OpticalCdTextConversionTests
{
    private static MediaImageDocument Document(int writer, bool text, bool discMetadata = false, bool trackMetadata = false)
    {
        var track = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 0, 1, 2048, 0, 2048, new Bytes(), 0)
        { Metadata = trackMetadata ? new Dictionary<string, string> { ["cdiCdText"] = "AQID" } : new Dictionary<string, string>() };
        var metadata = new Dictionary<string, string>();
        if (writer == 1) metadata["mediaProfile"] = "Dreamcast GD-ROM";
        if (discMetadata) metadata["cdiDiscCdText"] = "AQID";
        return MediaImageDocument.CreateUnexplored(new MediaSourceDescriptor("memory", []),
            writer == 1 ? OpticalImageFormatIds.BinCue : OpticalImageFormatIds.Iso, MediaKind.Optical,
            new OpticalMediaImageRepresentation(null, [track], cdTextPacks: text ? [new OpticalCdTextPack(new byte[16])] : []), [], metadata);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void WritersRejectCdTextInsteadOfDroppingIt(int kind)
    {
        IMediaImageWriter writer = kind == 0 ? new IsoWriter() : kind == 1 ? new GdiWriter() : new DiscJugglerCdiWriter();
        string format = kind == 0 ? OpticalImageFormatIds.Iso : kind == 1 ? OpticalImageFormatIds.Gdi : OpticalImageFormatIds.DiscJugglerCdi;
        string extension = kind == 0 ? ".iso" : kind == 1 ? ".gdi" : ".cdi";
        Assert.True(writer.CanWrite(Document(kind, false), format, extension));
        Assert.False(writer.CanWrite(Document(kind, true), format, extension));
    }
    [Fact]
    public void CdiAcceptsCdTextButRejectsConflictingRepresentationsAndMalformedTrackBlocks()
    {
        var writer = new DiscJugglerCdiWriter();
        Assert.True(writer.CanWrite(Document(2, true), OpticalImageFormatIds.DiscJugglerCdi, ".cdi"));
        Assert.False(writer.CanWrite(Document(2, true, true), OpticalImageFormatIds.DiscJugglerCdi, ".cdi"));
        Assert.False(writer.CanWrite(Document(2, false, false, true), OpticalImageFormatIds.DiscJugglerCdi, ".cdi"));
    }
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void CdiTrackBlocksRejectIncompleteFieldsAndTrailingBytes(int variant)
    {
        byte[] valid = new byte[18];
        Assert.True(DiscJugglerCdiCdText.ValidateTrackBlocks(1, valid));
        byte[] invalid = variant == 0 ? valid[..^1] : variant == 1 ? valid.Concat(new byte[] { 0 }).ToArray() : valid.ToArray();
        if (variant == 2) invalid[0] = 18;
        Assert.False(DiscJugglerCdiCdText.ValidateTrackBlocks(1, invalid));
    }
    private static IMediaRepresentationConverter Converter(string name)
        => (IMediaRepresentationConverter)Activator.CreateInstance(typeof(OpticalMediaImageRepresentation).Assembly.GetType(
            "RetroMediaLab.MediaEngine.Images.Conversion.Optical." + name)!, true)!;
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void IntermediateGdiConversionRejectsAllCdTextSources(int source)
    {
        var converter = Converter("GdRomCueToGdiRepresentationConverter");
        Assert.True(converter.CanConvert(Document(1, false), OpticalImageFormatIds.Gdi, MediaRepresentationKind.OpticalTracks));
        Assert.False(converter.CanConvert(Document(1, source == 0, source == 1, source == 2),
            OpticalImageFormatIds.Gdi, MediaRepresentationKind.OpticalTracks));
    }
    [Fact]
    public async Task DestructiveIsoConversionReportsExistingMetadataLossCode()
    {
        var converter = Converter("OpticalIsoRepresentationConverter");
        foreach (bool disc in new[] { false, true })
        {
            var result = await converter.ConvertAsync(Document(0, !disc, disc), OpticalImageFormatIds.Iso,
                MediaRepresentationKind.OpticalTracks, new Dictionary<string, string>());
            Assert.Contains("Conversion.OpticalLoss.Metadata", result.Losses);
        }
    }
    private sealed class Bytes : IMediaRandomAccessData
    {
        public long Length => 2048;
        public ValueTask ReadExactlyAsync(long offset, Memory<byte> data, CancellationToken token = default) => ValueTask.CompletedTask;
    }
}
