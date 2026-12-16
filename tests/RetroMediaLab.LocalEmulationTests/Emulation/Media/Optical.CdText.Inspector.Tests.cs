using System.Text;
using RetroMediaLab.MediaFileSystems.Interfaces;
using RetroMediaLab.App.Presenters.Visualization;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;

namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

public sealed class OpticalCdTextInspectorTests
{
    private static MediaImageDocument Document(params OpticalCdTextPack[] packs)
        => MediaImageDocument.CreateUnexplored(new MediaSourceDescriptor("memory", []), OpticalImageFormatIds.BinCue, MediaKind.Optical,
            new OpticalMediaImageRepresentation(null, [Track(1, 0), Track(2, 10)], cdTextPacks: packs), [], new Dictionary<string, string>());

    [Fact]
    public void MissingCdTextCreatesNoCdTextSection()
    {
        var presenter = new OpticalMediaInspectorPresenter((key, _) => key);
        var document = Document();
        var model = presenter.BuildRenderModel(document);
        var inspector = presenter.BuildInspectorModel(document, model, null);
        Assert.DoesNotContain(inspector.Sections, section => section.Title.StartsWith("Visual.CdText", StringComparison.Ordinal));
    }

    [Fact]
    public void SelectionShowsAllLanguagesAndOnlySelectedTrackText()
    {
        var first = OpticalCdTextDecoderTests.Block(0, 9, 2,
            OpticalCdTextDecoderTests.Pack(0x80, 0, 0, Encoding.ASCII.GetBytes("A\0B\0C\0")));
        var second = OpticalCdTextDecoderTests.Block(0, 15, 2,
            OpticalCdTextDecoderTests.Pack(0x80, 0, 0x10, Encoding.ASCII.GetBytes("D\0E\0F\0")));
        var document = Document(first.Concat(second).ToArray());
        var presenter = new OpticalMediaInspectorPresenter((key, _) => key);
        var model = presenter.BuildRenderModel(document);
        foreach (int index in new[] { 0, 1 })
        {
            var inspector = presenter.BuildInspectorModel(document, model, model.Tracks[index]);
            var values = inspector.Sections.SelectMany(section => section.Entries).Select(entry => entry.Value).ToArray();
            Assert.Contains(index == 0 ? "B" : "C", values);
            Assert.Contains(index == 0 ? "E" : "F", values);
            Assert.DoesNotContain(index == 0 ? "C" : "B", values);
            Assert.Equal(2, inspector.Sections.Count(section => section.Title == "Visual.CdTextTrackBlockTitle"));
        }
    }

    [Fact]
    public void TechnicalDiagnosticsAreLocalizedWithoutLosingTheirParameters()
    {
        var pack = OpticalCdTextDecoderTests.Pack(0x80, 0, 0, Encoding.ASCII.GetBytes("A\0"));
        var document = Document(new OpticalCdTextPack(pack.BinaryData.Span, 1));
        var keys = new List<string>();
        var presenter = new OpticalMediaInspectorPresenter((key, args) =>
        {
            keys.Add(key);
            return key + ":" + string.Join(";", args);
        });
        var model = presenter.BuildRenderModel(document);
        var inspector = presenter.BuildInspectorModel(document, model, null);
        Assert.Contains("Visual.CdTextDiagnostic.InvalidPackChecksum", keys);
        Assert.Contains("Visual.CdTextDiagnostic.BlockDiagnostic", keys);
        Assert.Contains(inspector.Sections.SelectMany(section => section.Entries), entry => entry.Value.Contains("InvalidPackChecksum:0"));
    }
    private static OpticalTrackDescriptor Track(int number, long start)
        => new(1, number, OpticalTrackMode.Audio, start, 10, 2352, 0, 2352, new Bytes(), 0);
    private sealed class Bytes : IMediaRandomAccessData
    {
        public long Length => 23520;
        public ValueTask ReadExactlyAsync(long offset, Memory<byte> data, CancellationToken token = default)
            => ValueTask.CompletedTask;
    }
}
