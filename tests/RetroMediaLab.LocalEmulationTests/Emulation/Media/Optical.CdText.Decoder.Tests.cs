using System.IO;
using RetroMediaLab.MediaEngine.Enums;
using System.Text;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.BinCue;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

public sealed class OpticalCdTextDecoderTests
{
    internal static OpticalCdTextPack Pack(byte type, int track, int position, byte[] payload)
    {
        byte[] raw = new byte[16]; raw[0] = type; raw[1] = (byte)track; raw[3] = (byte)position;
        payload.CopyTo(raw, 4); return new(raw);
    }
    internal static OpticalCdTextPack[] Block(byte code, byte language, int lastTrack, params OpticalCdTextPack[] fields)
    {
        int block = fields.Length == 0 ? 0 : fields[0].BlockNumber;
        byte[] info = new byte[36]; info[0] = code; info[1] = 1; info[2] = (byte)lastTrack; info[3] = 9;
        foreach (var field in fields) info[4 + field.Type - 0x80]++;
        info[19] = 3; info[20 + block] = (byte)(fields.Length + 2); info[28 + block] = language;
        return fields.Concat(Enumerable.Range(0, 3).Select(i => Pack(0x8F, i, block << 4, info.AsSpan(i * 12, 12).ToArray())))
            .Select((pack, i) => { byte[] raw = pack.BinaryData.ToArray(); raw[2] = (byte)i; raw[3] = (byte)((raw[3] & 0x7F) | (code >= 0x80 ? 0x80 : 0)); return new OpticalCdTextPack(raw); }).ToArray();
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void UniformDoubleByteFlagMustMatchTheDeclaredTextEncoding(bool japanese)
    {
        var packs = Block(japanese ? (byte)0x80 : (byte)0, 9, 1,
            Pack(0x80, 0, 0, japanese ? new byte[] { 0x93, 0xFA, 0, 0 } : Encoding.ASCII.GetBytes("A\0B\0")));
        packs = packs.Select(pack =>
        {
            byte[] raw = pack.BinaryData.ToArray(); raw[3] ^= 0x80;
            return new OpticalCdTextPack(raw);
        }).ToArray();
        var result = OpticalCdTextDecoder.Decode(packs);
        Assert.Empty(result.Blocks);
        Assert.Equal(OpticalCdTextDiagnosticCode.InconsistentDoubleByteFlag, Assert.Single(result.Diagnostics).Code);
    }

    [Theory]
    [InlineData(false, 0)] [InlineData(false, 1)] [InlineData(true, 0)] [InlineData(true, 1)]
    public void InconsistentDoubleByteFlagIsRejected(bool japanese, int changedPack)
    {
        var packs = Block(japanese ? (byte)0x80 : (byte)0, 9, 1,
            Pack(0x80, 0, japanese ? 0x80 : 0, japanese ? new byte[] { 0x93, 0xFA, 0, 0 } : Encoding.ASCII.GetBytes("A\0B\0")));
        byte[] raw = packs[changedPack].BinaryData.ToArray();
        raw[3] ^= 0x80;
        packs[changedPack] = new OpticalCdTextPack(raw);
        var result = OpticalCdTextDecoder.Decode(packs);
        Assert.Empty(result.Blocks);
        Assert.Equal(OpticalCdTextDiagnosticCode.InconsistentDoubleByteFlag, Assert.Single(result.Diagnostics).Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void TextUsesItsDeclaredCharacterSet(int variant)
    {
        byte[] text = variant == 2 ? [0x93, 0xFA, 0x96, 0x7B, 0, 0, 0x8B, 0xC8, 0, 0]
            : Encoding.Latin1.GetBytes(variant == 0 ? "\u00C9t\u00E9\0Piste\0" : "Album\0Song\0");
        var metadata = OpticalCdTextDecoder.Decode(Block(variant == 2 ? (byte)0x80 : (byte)variant, 0x0F, 1,
            Pack(0x80, 0, variant == 2 ? 0x80 : 0, text)));
        Assert.Empty(metadata.Diagnostics);
        var block = Assert.Single(metadata.Blocks);
        Assert.Equal(variant == 2 ? "\u65E5\u672C" : variant == 0 ? "\u00C9t\u00E9" : "Album", block.GetTitle());
        Assert.Equal(variant == 2 ? "\u66F2" : variant == 0 ? "Piste" : "Song", block.GetTitle(1));
    }
    [Fact]
    public void LanguagesLongStringsAndRepeatStayIndependent()
    {
        var french = Block(0, 0x0F, 1, Pack(0x80, 0, 0, Encoding.ASCII.GetBytes("ABCDEFGHIJKL")),
            Pack(0x80, 0, 12, Encoding.ASCII.GetBytes("MNO\0Track\0")));
        var english = Block(0, 9, 2, Pack(0x81, 1, 0x10, Encoding.ASCII.GetBytes("Same\0\t\0")));
        var metadata = OpticalCdTextDecoder.Decode(french.Concat(english).ToArray());
        Assert.Empty(metadata.Diagnostics);
        Assert.Equal("ABCDEFGHIJKLMNO", metadata.GetLanguage(0x0F)!.GetTitle());
        Assert.Equal("Track", metadata.GetBlock(0)!.GetTitle(1));
        Assert.Equal("Same", metadata.GetLanguage(9)!.GetPerformer(1));
        Assert.Equal("Same", metadata.GetBlock(1)!.GetPerformer(2));
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void InvalidDataProducesDiagnosticsWithoutInventedText(int failure)
    {
        var packs = Block(failure == 2 ? (byte)1 : (byte)0, 0x0F, 1,
            Pack(0x80, 0, 0, failure == 2 ? [0xE9, 0, 0] : Encoding.ASCII.GetBytes("Album\0Song\0")));
        if (failure == 0) packs[0] = new OpticalCdTextPack(packs[0].BinaryData.Span, 1);
        if (failure == 1) packs = packs[1..];
        if (failure == 3) packs = packs[..^1];
        if (failure == 4) packs = Block(0x81, 0x0F, 1, packs[0]);
        var metadata = OpticalCdTextDecoder.Decode(packs);
        Assert.NotEmpty(metadata.Diagnostics);
        Assert.True(metadata.Blocks.Count == 0 || metadata.Blocks[0].GetTitle() is null);
    }
    [Fact]
    public void GenreTocAndIntervalsStaySeparate()
    {
        var packs = Block(0, 9, 1, Pack(0x87, 0, 0, [0, 2, 82, 111, 99, 107, 0]),
            Pack(0x88, 0, 0, [1, 1, 0, 0, 3, 0]), Pack(0x88, 1, 0, [0, 2, 0]),
            Pack(0x89, 1, 0, [1, 2, 0, 0, 0, 0, 0, 2, 0, 0, 3, 0]), Pack(0x8A, 0, 0, [1, 2, 3]));
        var metadata = OpticalCdTextDecoder.Decode(packs); var block = Assert.Single(metadata.Blocks);
        Assert.Equal((ushort?)2, block.GenreCode); Assert.Equal("Rock", block.GenreDescription);
        Assert.Equal(225, block.Toc!.LeadOutAbsoluteFrame); Assert.Equal(150, block.Toc.TrackAbsoluteFrames[1]);
        Assert.Equal(new OpticalCdTextInterval(1, 1, 2, 150, 225), Assert.Single(block.Intervals));
        Assert.Contains(metadata.Diagnostics, value => value.Code == OpticalCdTextDiagnosticCode.RawTypePreserved && Convert.ToInt32(value.Arguments[0]) == 0x8A);
    }
    [Fact]
    public void ChecksumValidityIsNullableAndMetadataIsLazy()
    {
        var zero = new OpticalCdTextPack(new byte[16]);
        Assert.Equal((ushort)0xFFFF, OpticalCdTextReader.ComputeChecksum(zero));
        Assert.Null(OpticalCdTextReader.IsChecksumValid(zero));
        Assert.True(OpticalCdTextReader.IsChecksumValid(new OpticalCdTextPack(new byte[16], 0xFFFF)));
        Assert.False(OpticalCdTextReader.IsChecksumValid(new OpticalCdTextPack(new byte[16], 0)));
        var image = new OpticalMediaImageRepresentation(null, cdTextPacks: Block(0, 9, 1, Pack(0x80, 0, 0, Encoding.ASCII.GetBytes("A\0B\0"))));
        Assert.Same(image.CdTextMetadata, image.CdTextMetadata);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task CdtVariantsPreserveSourceCrc(int variant)
    {
        var first = Pack(0x80, 0, 0, Encoding.ASCII.GetBytes("A\0B\0"));
        var invalid = new OpticalCdTextPack(Pack(0x8A, 0, 0, [1, 2]).BinaryData.Span, 0x1234);
        using var output = new MemoryStream(); await CdTextFile.WriteAsync([first, invalid], output);
        byte[] raw = output.ToArray();
        if (variant >= 2)
        {
            byte[] header = new byte[4]; BinaryPrimitives.WriteUInt16BigEndian(header, (ushort)(raw.Length + 2));
            raw = [.. header, .. raw];
        }
        if (variant % 2 == 1) raw = [.. raw, 0];
        var restored = CdTextFile.Parse(raw); Assert.Equal(2, restored.Count);
        Assert.Equal(first.BinaryData.ToArray(), restored[0].BinaryData.ToArray());
        Assert.True(OpticalCdTextReader.IsChecksumValid(restored[0]));
        Assert.Equal((ushort?)0x1234, restored[1].RecordedChecksum);
        using var second = new MemoryStream(); await CdTextFile.WriteAsync(restored, second);
        Assert.Equal(output.ToArray(), second.ToArray());
    }
    [Fact]
    public async Task CuePlacesCdTextBeforeFileAndRejectsLateOrRepeatedDeclarations()
    {
        var reader = new CueSheetReader();
        var sheet = reader.Parse(["CDTEXTFILE \"Album.cdt\"", "FILE \"Track.bin\" BINARY", "TRACK 01 AUDIO", "INDEX 01 00:00:00"]);
        Assert.Equal("Album.cdt", sheet.CdTextFile);
        using var output = new MemoryStream(); await new CueSheetWriter().WriteAsync(sheet, output);
        Assert.StartsWith("CDTEXTFILE \"Album.cdt\"", Encoding.UTF8.GetString(output.ToArray()));
        Assert.Throws<InvalidDataException>(() => reader.Parse(["FILE Track.bin BINARY", "CDTEXTFILE Album.cdt"]));
        Assert.Throws<InvalidDataException>(() => reader.Parse(["CDTEXTFILE Album.cdt", "CDTEXTFILE Other.cdt"]));
    }
}
