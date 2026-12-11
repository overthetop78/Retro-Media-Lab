using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Samsung.SSP1601;
using RetroMediaLab.Chips.Memory.Flash.Cfi;
using RetroMediaLab.Chips.Memory.Serial.I2c;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;
using RetroMediaLab.Emulation.Interfaces;
using System.Reflection;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;
public sealed class CddMediaTests
{
    [Fact]
    public void OwningDriveReplacesOnlyAfterSuccessfulMount()
    {
        using var firstImage = new OpticalDisc(75);
        using var rejectedImage = new OpticalDisc(0);
        using var nextImage = new OpticalDisc(90);
        using MediaEngineDisc first = Adapt(firstImage);
        using MediaEngineDisc rejected = Adapt(rejectedImage);
        using MediaEngineDisc next = Adapt(nextImage);
        using var drive = new CdDrive(new CdBus(), new BandLimitedBuffer(4096), CancellationToken.None);
        drive.Initialize(44100);
        drive.Mount(first);
        Assert.Throws<ArgumentException>(() => drive.Mount(rejected));
        Assert.False(firstImage.Disposed);
        Assert.False(rejectedImage.Disposed);
        Assert.Equal(1, drive.Loaded);
        Assert.Equal(75, drive.TrackEnd(0));
        drive.Mount(next);
        Assert.True(firstImage.Disposed);
        Assert.False(nextImage.Disposed);
        drive.Mount(next);
        Assert.False(nextImage.Disposed);
        drive.Unload();
        Assert.True(nextImage.Disposed);

        static MediaEngineDisc Adapt(IEmulationOpticalDisc image) =>
            (MediaEngineDisc)typeof(MediaEngineDisc).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                [typeof(IEmulationOpticalDisc), typeof(CancellationToken)], null)!
                .Invoke([image, CancellationToken.None]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RawSdkReadPreservesEveryRecordedByteAndItsFrameAddress(bool asynchronous)
    {
        using var image = new OpticalDisc(75) { AsynchronousRawRead = asynchronous };
        using MediaEngineDisc media = (MediaEngineDisc)typeof(MediaEngineDisc).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null,
            [typeof(IEmulationOpticalDisc), typeof(CancellationToken)], null)!
            .Invoke([image, CancellationToken.None]);
        byte[] raw = new byte[2352];
        media.ReadRaw(0, 10, raw);
        Assert.Equal(image.RawSector, raw);
        media.ReadRaw(0, -1, raw);
        Assert.Equal(149u, image.LastRawFrameAddress);
        media.ReadRaw(0, 10, raw);
        Assert.Equal(image.RawSector, raw);
        Assert.Equal(10, image.LastRawRelative);
        Assert.Equal(160u, image.LastRawFrameAddress);
    }

    [Fact]
    public void InvalidMountPreservesBorrowedMediaAndAudioPosition()
    {
        var bus = new CdBus();
        using var media = new FakeDisc();
        using var drive = new Cdd(bus, new BandLimitedBuffer(4096), CancellationToken.None);
        drive.Initialize(44100);
        drive.Mount(media);
        drive.Index = 1;
        drive.Lba = 75;
        drive.SeekAudio(1, 75);
        bus.Registers[0x36 >> 1].High = 0;
        drive.ReadAudio(64);
        byte[] expected = new byte[Cdd.ContextSize];
        drive.SaveContext(expected);
        foreach (var tracks in new CdTrack[][]
        {
            [], Enumerable.Range(0, 100).Select(i => new CdTrack(i, i + 1, 1)).ToArray(),
            [new(0, 0, 1)], [new(0, 80, 1), new(75, 150, 0)],
            [new(0, 75, 3)], [new(0, 151, 1)]
        })
        {
            using var invalid = new FakeDisc { Tracks = tracks };
            Assert.Throws<ArgumentException>(() => drive.Mount(invalid));
            byte[] actual = new byte[expected.Length];
            drive.SaveContext(actual);
            Assert.Equal(expected, actual);
            Assert.False(media.Disposed);
            Assert.False(invalid.Disposed);
        }
        drive.ReadAudio(32);
        Assert.Equal(64L, media.LastAudioOffset);
        using var replacement = new FakeDisc { Tracks = [new(0, 50, 1), new(75, 150, 0)] };
        drive.Mount(replacement);
        Assert.False(media.Disposed);
        drive.Lba = 20;
        drive.ReadData(new byte[2048], []);
        Assert.Equal(20, replacement.LastDataLba);
    }

    [Fact]
    public void CdReadsSectorsThroughBorrowedMediaAndPreservesItsOwner()
    {
        CdBus bus = new();
        FakeDisc media = new();
        BandLimitedBuffer output = new(4096);
        Cdd drive = new(bus, output, CancellationToken.None);
        try
        {
            drive.Initialize(44100);
            drive.Mount(media);
            drive.Lba = 10;
            byte[] data = new byte[2048];
            drive.ReadData(data, []);
            Assert.Equal(10, media.LastDataLba);
            Assert.All(data, value => Assert.Equal(0x5a, value));
            byte[] raw = new byte[2352];
            Assert.True(drive.ReadRaw(raw));
            Assert.All(raw, value => Assert.Equal(0x5a, value));
            drive.Lba = -1; Assert.True(drive.ReadRaw(raw)); Assert.Equal(-1, media.LastDataLba); drive.Lba = 10;
            drive.Status = 1;
            drive.Update();
            Assert.Equal(11, drive.Lba);
            Assert.NotEqual(0u, bus.DecoderHeader);
            drive.Unload();
            Assert.False(media.Disposed);
            Assert.False(drive.ReadRaw(raw));
        }
        finally
        {
            try
            {
                drive.Dispose();
            }
            finally
            {
                media.Dispose();
            }
        }
    }

    [Fact]
    public void CdSnapshotResumesAtTheSamePcmSampleOffset()
    {
        CdBus bus = new();
        FakeDisc media = new();
        BandLimitedBuffer output = new(4096);
        Cdd drive = new(bus, output, CancellationToken.None);
        try
        {
            drive.Initialize(44100);
            drive.Mount(media);
            drive.Index = 1;
            drive.Lba = 75;
            drive.SeekAudio(1, 75);
            bus.Registers[0x36 >> 1].High = 0;
            drive.ReadAudio(64);
            Assert.Equal(0L, media.LastAudioOffset);
            byte[] state = new byte[Cdd.ContextSize];
            drive.SaveContext(state);
            drive.ReadAudio(32);
            Assert.Equal(64L, media.LastAudioOffset);
            drive.ReadAudio(32);
            Assert.Equal(96L, media.LastAudioOffset);
            drive.LoadContext(state);
            drive.ReadAudio(32);
            Assert.Equal(64L, media.LastAudioOffset);
        }
        finally
        {
            try
            {
                drive.Dispose();
            }
            finally
            {
                media.Dispose();
            }
        }
    }

    private sealed class CdBus : ICddBus
    {
        public Register16[] Registers { get; } = new Register16[256];
        public byte PendingInterrupts { get; set; }
        public uint DecoderHeader { get; private set; }
        public bool MegaSdEnabled => false;

        public void UpdateSubIrq(uint mask)
        {
        }

        public void UpdateDecoder(uint header) => DecoderHeader = header;
        public void UpdateMegaSdCdda(uint samples)
        {
        }
    }

    private sealed class FakeDisc : ICdDriveMedia, IDisposable
    {
        public IReadOnlyList<CdTrack> Tracks { get; init; } = [new(0, 75, 1), new(75, 150, 0)];
        public int LeadOutLba => 150;
        public bool HasSubchannel => false;
        public bool Disposed { get; private set; }
        public int LastDataLba { get; private set; }
        public long LastAudioOffset { get; private set; }

        public void ReadData(int lba, Span<byte> destination, Span<byte> subheader)
        {
            LastDataLba = lba;
            destination.Fill(0x5a);
        }

        public void ReadRaw(int track, int lba, Memory<byte> destination) { LastDataLba = lba; destination.Span.Fill(0x5a); }

        public int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination)
        {
            LastAudioOffset = sampleFrame;
            for (int i = 0; i < destination.Length; i++)
                destination[i] = (short)(1000 + sampleFrame + i);
            return destination.Length / 2;
        }

        public void ReadSubchannel(int lba, Span<byte> destination) => destination.Clear();
        public void Dispose() => Disposed = true;
    }

    private sealed class OpticalDisc(long sectors) : IEmulationOpticalDisc
    {
        public IReadOnlyList<IEmulationOpticalTrack> Tracks { get; } = [new OpticalTrack(sectors)];
        public string FormatId => "synthetic";
        public bool IsBinCue => false;
        public bool AudioBigEndian => false;
        public bool Disposed { get; private set; }
        public bool AsynchronousRawRead { get; init; }
        public byte[] RawSector { get; } = Enumerable.Range(0, 2352).Select(i => (byte)(i * 13 + 7)).ToArray();
        public long LastRawRelative { get; private set; }
        public uint LastRawFrameAddress { get; private set; }
        public int FindTrack(long lba) => 0;
        public async ValueTask ReadRawSectorAsync(int trackIndex, long relativeSector, uint frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
        {
            if (AsynchronousRawRead) await Task.Yield();
            LastRawRelative = relativeSector;
            LastRawFrameAddress = frameAddress;
            RawSector.AsSpan().CopyTo(destination.Span);
        }
        public Task PrecacheAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public ValueTask ReadStoredSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default)
        {
            destination.Span.Clear();
            return ValueTask.CompletedTask;
        }
        public ValueTask<byte[]?> ReadSubchannelAsync(int trackIndex, long relativeSector, CancellationToken cancellationToken = default) => ValueTask.FromResult<byte[]?>(null);
        public void Dispose() => Disposed = true;
    }

    private sealed class OpticalTrack(long sectors) : IEmulationOpticalTrack
    {
        public int TrackNumber => 1;
        public int SessionNumber => 1;
        public long FirstSector => 0;
        public long SectorCount => sectors;
        public int StoredSectorSize => 2048;
        public int UserDataOffset => 0;
        public int UserDataLength => 2048;
        public long PregapSectors => 0;
        public long PostgapSectors => 0;
        public long StoredPregapSectors => 0;
        public bool HasSubchannels => false;
        public int LoopMode => 0;
        public int LoopOffset => 0;
        public bool IsAudio => false;
        public bool IsMode2 => false;
    }
}
