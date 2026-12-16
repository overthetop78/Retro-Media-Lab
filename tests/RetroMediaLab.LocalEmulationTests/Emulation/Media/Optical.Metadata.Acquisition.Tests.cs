using System.IO;
using System.Reflection;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;

namespace RetroMediaLab.LocalEmulationTests.Emulation.Media;

public sealed class OpticalMetadataAcquisitionTests
{
    [Theory]
    [InlineData(false, 0)] [InlineData(true, 0)]
    [InlineData(false, 1)] [InlineData(true, 1)]
    [InlineData(false, 2)] [InlineData(true, 2)]
    public void VerificationKeepsTheInitialStateAndDiagnostic(bool invalidChecksum, int failure)
    {
        var drive = new Source(invalidChecksum, failure);
        var original = RetroMediaLab.MediaEngine.Images.Reading.Optical.OpticalCdTextReader.ParseMmcResponse(drive.ReadCdText());
        string? initialDiagnostic = invalidChecksum ? OpticalCdAcquisitionConstants.InvalidCdTextChecksum : null;
        var results = new List<OpticalMetadataAcquisition>
        {
            new("CD-TEXT", null, OpticalMetadataAcquisitionState.Acquired, initialDiagnostic)
        };
        var verify = typeof(OpticalCdTrackAcquisition).GetMethod("VerifyCdText", BindingFlags.NonPublic | BindingFlags.Static)!;
        verify.Invoke(null, [drive, original, results, CancellationToken.None]);
        var result = Assert.Single(results);
        Assert.Equal(OpticalMetadataAcquisitionState.Acquired, result.State);
        Assert.Equal(initialDiagnostic, result.Diagnostic);
        Assert.Equal(failure == 0 ? OpticalMetadataAcquisitionState.Acquired : failure == 1
            ? OpticalMetadataAcquisitionState.ReadError : OpticalMetadataAcquisitionState.NotSupported, result.VerificationState);
        if (failure != 0) Assert.Contains("verification", result.VerificationDiagnostic!);
        var acquisition = new OpticalCdAcquisitionResult([], results, original);
        Assert.Equal(!invalidChecksum && failure == 0, acquisition.HasCompleteMetadata);
    }

    internal sealed class Source(bool invalidChecksum, int failure) : IOpticalCdTrackReader
    {
        private int reads;
        public byte[] ReadCdText()
        {
            if (++reads > 1)
            {
                if (failure == 1) throw new IOException("verification read error");
                if (failure == 2) throw new NotSupportedException("verification unsupported");
            }
            var packs = OpticalCdTextDecoderTests.Block(0, 9, 1,
                OpticalCdTextDecoderTests.Pack(0x80, 0, 0, System.Text.Encoding.ASCII.GetBytes("A\0B\0")));
            byte[] data = RetroMediaLab.MediaEngine.Images.Writing.Optical.OpticalCdTextWriter.Serialize(packs);
            if (invalidChecksum) data[16] ^= 1;
            var response = new byte[4 + data.Length];
            BinaryPrimitives.WriteUInt16BigEndian(response, checked((ushort)(response.Length - 2)));
            data.CopyTo(response, 4);
            return response;
        }
        public string? ReadMediaCatalogNumber() => null;
        public string? ReadTrackIsrc(int track) => null;
        public byte[] ReadTableOfContents() => [0,18,1,1,0,0x10,1,0,0,0,0,0,0,0x10,0xAA,0,0,0,0,4];
        public byte[] ReadFullTableOfContents() => [0,46,1,1,
            1,0x10,0,0xA0,0,0,0,0,1,0,0,
            1,0x10,0,0xA1,0,0,0,0,1,0,0,
            1,0x10,0,0xA2,0,0,0,0,0,2,4,
            1,0x10,0,1,0,0,0,0,0,2,0];
        public byte[] ReadRawCdSectors(uint first, byte count, bool audio) => new byte[count * 2352];
        public byte[] ReadRawCdFrames(uint first, byte count) => new byte[count * 2448];
        public byte[] ReadRawCdSectorsWithSubchannels(uint first, byte count, bool audio) => ReadRawCdFrames(first, count);
    }
}
