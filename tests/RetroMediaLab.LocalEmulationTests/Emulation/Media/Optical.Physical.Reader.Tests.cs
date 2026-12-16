using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Runtime.Versioning;
using RetroMediaLab.Infrastructure.Hardware.Media;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;
namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

[SupportedOSPlatform("windows")]
public sealed class OpticalPhysicalReaderTests
{
    [PhysicalOpticalFact]
    public async Task AcquireSelectedDisc()
    {
        string? selected = Environment.GetEnvironmentVariable("RML_OPTICAL_PHYSICAL_DRIVE");
        Assert.False(string.IsNullOrWhiteSpace(selected));
        string folder = Path.GetFullPath("F:/GW GUI/artifacts/Tests_MediaEngine/Optical/Temporary/Acquisition.Physical");
        string result = Path.GetFullPath($"F:/GW GUI/artifacts/Tests_MediaEngine/Optical/Results/Optical.Acquisition.Physical.{selected![0]}.json");
        Directory.CreateDirectory(folder);
        long start = Stopwatch.GetTimestamp();
        try
        {
            using var transport = WindowsOpticalScsiTransport.Open(selected!);
            var reader = new CountingReader(transport);
            string ccd = Path.Combine(folder, "Disc.ccd");
            var acquisition = await new OpticalCdTrackAcquisition().ReadCloneCdAsync(reader, ccd);
            double seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
            var descriptor = await new CloneCdDescriptorReader().ReadAsync(ccd);
            Assert.Equal(acquisition.CdTextPacks.Count, descriptor.CdTextPacks.Count);
            for (int i = 0; i < acquisition.CdTextPacks.Count; i++)
                Assert.Equal(acquisition.CdTextPacks[i].BinaryData.ToArray(), descriptor.CdTextPacks[i].BinaryData.ToArray());
            long img = new FileInfo(Path.ChangeExtension(ccd, ".img")).Length;
            long sub = new FileInfo(Path.ChangeExtension(ccd, ".sub")).Length;
            Assert.Equal(img / 2352 * 96, sub);
            Assert.Equal((img / 2352 + 5) / 6, reader.FrameReads);
            using var session = await OpticalDiscSession.OpenAsync(ccd);
            byte[] sector = new byte[2448];
            await session.ReadRawSectorAsync(0, 0, 150, sector);
            await File.WriteAllTextAsync(result, JsonSerializer.Serialize(new { Drive = selected, Success = true, Seconds = seconds,
                ImageBytes = img, SubchannelBytes = sub, MiBPerSecond = (img + sub) / 1048576d / seconds,
                reader.FrameReads, reader.TocReads, reader.FullTocReads,
                acquisition.HasCompleteMetadata, AcquisitionMetadata = acquisition.Metadata,
                CdTextPackCount = acquisition.CdTextPacks.Count, StoredCdTextPackCount = descriptor.CdTextPacks.Count, Tracks = descriptor.Tracks.Select(t => new { t.Number, t.Mode, t.Indexes }) }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(result, JsonSerializer.Serialize(new { Drive = selected, Success = false, Error = error.ToString(),
                Seconds = Stopwatch.GetElapsedTime(start).TotalSeconds }, new JsonSerializerOptions { WriteIndented = true }));
            throw;
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
    [PhysicalOpticalFact]
    public void ReadFullTocOnSelectedDrive()
    {
        string? selected = Environment.GetEnvironmentVariable("RML_OPTICAL_PHYSICAL_DRIVE");
        Assert.False(string.IsNullOrWhiteSpace(selected));
        using var transport = WindowsOpticalScsiTransport.Open(selected!);
        byte[] toc = transport.ReadFullTableOfContents();
        int declared = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(toc) + 2;
        Assert.Equal(declared, toc.Length);
        Assert.True(declared > 4 && (declared - 4) % 11 == 0);
        string result = Path.GetFullPath($"F:/GW GUI/artifacts/Tests_MediaEngine/Optical/Results/Optical.FullToc.Corrected.{selected![0]}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(result)!);
        File.WriteAllText(result, JsonSerializer.Serialize(new { Drive = selected, Success = true, DeclaredBytes = declared,
            ReturnedBytes = toc.Length, Data = Convert.ToHexString(toc) }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private delegate byte[] ReadCommand(ReadOnlySpan<byte> command, int length, int maximumTransferLength = 16384);
    [PhysicalOpticalFact]
    public void DiagnoseSelectedReader()
    {
        string? selected = Environment.GetEnvironmentVariable("RML_OPTICAL_PHYSICAL_DRIVE");
        Assert.False(string.IsNullOrWhiteSpace(selected));
        using var transport = WindowsOpticalScsiTransport.Open(selected!);
        var read = typeof(WindowsOpticalScsiTransport).GetMethod("Read", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.CreateDelegate<ReadCommand>(transport);
        var results = new List<object>();
        void Capture(string name, Func<byte[]> operation)
        {
            long start = Stopwatch.GetTimestamp();
            try
            {
                byte[] data = operation();
                results.Add(new { Command = name, Success = true, Milliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds,
                    Data = Convert.ToHexString(data), Text = name == "INQUIRY" && data.Length >= 36 ? System.Text.Encoding.ASCII.GetString(data, 8, 28).Trim() : null });
            }
            catch (Exception error)
            {
                results.Add(new { Command = name, Success = false, Milliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds,
                    Error = error.Message, Type = error.GetType().FullName });
            }
        }
        Capture("INQUIRY", transport.Inquiry);
        Capture("TEST UNIT READY", () => read(new byte[6], 0));
        Capture("READ CAPACITY", transport.ReadCapacity);
        Capture("READ TOC formatted", transport.ReadTableOfContents);
        Capture("READ TOC full", transport.ReadFullTableOfContents);
        string result = Path.GetFullPath($"F:/GW GUI/artifacts/Tests_MediaEngine/Optical/Results/Optical.Reader.Diagnostic.{selected![0]}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(result)!);
        File.WriteAllText(result, JsonSerializer.Serialize(new { Drive = selected, Commands = results }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [PhysicalOpticalFact]
    public void ReadMetadataOnSelectedDrive()
    {
        string? selected = Environment.GetEnvironmentVariable("RML_OPTICAL_PHYSICAL_DRIVE");
        Assert.False(string.IsNullOrWhiteSpace(selected));
        using var transport = WindowsOpticalScsiTransport.Open(selected!);
        var results = new List<object>();
        void Capture(string name, Func<object?> read)
        {
            try { results.Add(new { Command = name, Success = true, Result = read() }); }
            catch (Exception error) { results.Add(new { Command = name, Success = false, Error = error.Message, Type = error.GetType().FullName }); }
        }
        Capture("CD-TEXT support", () => transport.SupportsCdText());
        Capture("CD-TEXT", () =>
        {
            byte[] data = transport.ReadCdText();
            var packs = OpticalCdTextReader.ParseMmcResponse(data);
            var metadata = OpticalCdTextDecoder.Decode(packs);
            return new { PackCount = packs.Count, InvalidChecksums = packs.Count(pack => OpticalCdTextReader.IsChecksumValid(pack) is false),
                Blocks = metadata.Blocks.Count, metadata.Diagnostics, MmcData = Convert.ToHexString(data) };
        });
        Capture("MCN", () => transport.ReadMediaCatalogNumber());
        Capture("ISRC track 1", () => transport.ReadTrackIsrc(1));
        string path = Path.GetFullPath($"F:/GW GUI/artifacts/Tests_MediaEngine/Optical/Results/Optical.Metadata.Physical.{selected![0]}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(new { Drive = selected, Results = results }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private sealed class PhysicalOpticalFactAttribute : FactAttribute
    {
        public PhysicalOpticalFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RML_OPTICAL_PHYSICAL_DRIVE")))
                Skip = "Select a physical optical drive with RML_OPTICAL_PHYSICAL_DRIVE to run this hardware test.";
        }
    }

    private sealed class CountingReader(IOpticalCdTrackReader inner) : IOpticalCdTrackReader
    {
        public int FrameReads { get; private set; }
        public int TocReads { get; private set; }
        public int FullTocReads { get; private set; }
        public byte[] ReadTableOfContents() { TocReads++; return inner.ReadTableOfContents(); }
        public byte[] ReadFullTableOfContents() { FullTocReads++; return inner.ReadFullTableOfContents(); }
        public byte[] ReadCdText() => inner.ReadCdText();
        public string? ReadMediaCatalogNumber() => inner.ReadMediaCatalogNumber();
        public string? ReadTrackIsrc(int track) => inner.ReadTrackIsrc(track);
        public byte[] ReadRawCdFrames(uint first, byte count) { FrameReads++; return inner.ReadRawCdFrames(first, count); }
        public byte[] ReadRawCdSectors(uint first, byte count, bool audio) => throw new InvalidOperationException("Unexpected mode probe");
        public byte[] ReadRawCdSectorsWithSubchannels(uint first, byte count, bool audio) => throw new InvalidOperationException("Unexpected typed read");
    }
}
