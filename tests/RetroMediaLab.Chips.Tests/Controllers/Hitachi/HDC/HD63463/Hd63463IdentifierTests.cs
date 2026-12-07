using Disk = RetroMediaLab.Chips.Tests.Shared.Controllers.Disk;
using DiskSector = RetroMediaLab.Chips.Tests.Shared.Controllers.DiskSector;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;
using System.Threading.Tasks.Sources;
using System.IO;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.HDC.HD63463;

public sealed partial class Hd63463Tests
{
    [Theory]
    [InlineData(false, 0, 91)]
    [InlineData(false, 100000, 13)]
    [InlineData(true, 0, 91)]
    [InlineData(true, 100000, 13)]
    public void ReorderedSparseSectorsSelectTheNextDuplicateIdAndItsData(bool write, int advance, long index)
    {
        using var disk = new PhysicalDisk();
        var controller = PhysicalController(disk);
        controller.Advance(advance);
        RawRotationCommand(controller, write ? (byte)0x87 : (byte)0x40, Transfer(1, 0, 0, 0, 1));
        if (write)
        {
            var data = Enumerable.Repeat((byte)0xa5, 256).ToArray();
            Write(controller, data);
            Assert.Equal(data, disk.Sectors[index].Data.ToArray());
            Assert.All(disk.Sectors[index == 13 ? 91 : 13].Data.ToArray(), value => Assert.Equal((byte)(index == 13 ? 91 : 13), value));
        }
        else
        {
            WaitDrq(controller);
            Assert.Equal(disk.Sectors[index].Data.ToArray(), ReadAvailable(controller, 256));
        }
        Assert.Equal(0x60, controller.Status);
        Assert.Equal(1, disk.TrackQueries);
        Assert.Null(CachedTrack(controller, "_recordTrackSectors"));
    }

    [Fact]
    public void IdentifierCommandsUseActualTrackCountAndPreserveSparseDuplicateIds()
    {
        using var disk = new PhysicalDisk { Order = [13, 4, 91, 7, 19] };
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, 0x60, [1, 0, 0, 4, 0, 3]);
        controller.Advance(600000);
        Assert.True(controller.Drq);
        var data = ReadAvailable(controller, 512);
        Assert.Equal(new byte[] { 0, 0, 0, 3, 0, 0, 0, 0, 0, 0, 0, 1 }, data[..12]);
        Assert.Equal(new long[] { 19, 13, 4 }, disk.Reads);
        Assert.Equal(1, disk.TrackQueries);
        Assert.Null(CachedTrack(controller, "_identifierTrackSectors"));
    }

    [Fact]
    public void DeferredIdentifiersAndDataAreAwaitedBeforeUse()
    {
        using var disk = new PhysicalDisk { Deferred = true };
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 1, 1));
        WaitDrq(controller);
        Assert.Equal(disk.Sectors[4].Data.ToArray(), ReadAvailable(controller, 256));
        Assert.Equal(0x60, controller.Status);
        Assert.Equal(new long[] { 4, 4 }, disk.Reads); // Next matching ID, then its DATA field.
        Assert.Equal(2, disk.Pending.Count);
    }

    [Theory]
    [InlineData(0x40)]
    [InlineData(0x60)]
    public void EmptyPhysicalTracksReportAnErrorWithoutIndexingOrModuloByZero(byte command)
    {
        using var disk = new PhysicalDisk { Order = [] };
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, command, command == 0x40 ? Transfer(1, 0, 0, 0, 1) : [1, 0, 0, 0, 0, 1]);
        controller.Advance(400000);
        Assert.False(controller.Busy);
        Assert.False(controller.Drq);
        Assert.Equal(0x64, controller.Status);
        Assert.Empty(disk.Reads);
    }

    [Fact]
    public void PhysicalListsAreDiscardedOnFinishResetAndMediaNotification()
    {
        using var disk = new PhysicalDisk();
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 1, 1));
        WaitDrq(controller);
        Assert.NotNull(CachedTrack(controller, "_recordTrackSectors"));
        ReadAvailable(controller, 256);
        Assert.Null(CachedTrack(controller, "_recordTrackSectors"));
        disk.Order = [4, 91, 13];
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 1, 1));
        WaitDrq(controller);
        Assert.Equal(disk.Sectors[4].Data.ToArray(), ReadAvailable(controller, 256));
        Assert.Equal(2, disk.TrackQueries);
        RawRotationCommand(controller, 0x60, [1, 0, 0, 0, 0, 1]);
        Assert.NotNull(CachedTrack(controller, "_identifierTrackSectors"));
        controller.MediaChanged(0);
        Assert.NotNull(CachedTrack(controller, "_identifierTrackSectors"));
        Assert.Same(disk, CachedTrack(controller, "_selectedImage"));
        controller.Reset();
        Assert.Null(CachedTrack(controller, "_selectedImage"));
        Assert.Null(CachedTrack(controller, "_identifierTrackSectors"));
        Assert.Null(CachedTrack(controller, "_recordTrackSectors"));
    }

    [Fact]
    public void ReplacingSelectedMediaStopsTheActiveCommandButIdenticalNotificationsDoNot()
    {
        using var first = new PhysicalDisk();
        using var second = new PhysicalDisk();
        PhysicalDisk current = first;
        var controller = new Hd63463(_ => current, 8000000);
        controller.Configure(0, 0, 100, rotationsPerMinute: 3000);
        controller.Advance(150);
        SpecifyRotatingController(controller);
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 1, 1));
        Assert.True(controller.Busy);
        controller.MediaChanged(1);
        Assert.True(controller.Busy);
        controller.MediaChanged(0);
        Assert.True(controller.Busy);
        current = second;
        controller.MediaChanged(0);
        Assert.False(controller.Busy);
        Assert.False(controller.Drq);
        Assert.True(controller.Irq);
        controller.Advance(600000);
        Assert.Empty(second.Reads);
        Assert.Null(CachedTrack(controller, "_recordTrackSectors"));
    }
    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void HeaderCrcRejectsTheBadDuplicateAndPreservesUnknownOrValidHeaders(bool? valid)
    {
        using var disk = new PhysicalDisk();
        disk.Sectors[13] = disk.Sectors[13] with { HeaderIntegrityValid = false };
        disk.Sectors[91] = disk.Sectors[91] with { HeaderIntegrityValid = valid };
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 0, 1));
        WaitDrq(controller);
        Assert.Equal(disk.Sectors[91].Data.ToArray(), ReadAvailable(controller, 256));
        Assert.Equal(0x60, controller.Status);
    }

    [Fact]
    public void OnlyBadMatchingHeadersTimeOutWithoutReadingData()
    {
        using var disk = new PhysicalDisk();
        disk.Sectors[13] = disk.Sectors[13] with { HeaderIntegrityValid = false };
        disk.Sectors[91] = disk.Sectors[91] with { HeaderIntegrityValid = false };
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 0, 1));
        controller.Advance(600000);
        Assert.False(controller.Busy);
        Assert.False(controller.Drq);
        Assert.Equal(3, disk.Reads.Count);
    }
    [Fact]
    public void DataCrcFailureDoesNotMakeTheSearchSkipAValidHeader()
    {
        using var disk = new PhysicalDisk();
        disk.Sectors[91] = disk.Sectors[91] with { HeaderIntegrityValid = true, IntegrityValid = false };
        var controller = PhysicalController(disk);
        RawRotationCommand(controller, 0x40, Transfer(1, 0, 0, 0, 1));
        controller.Advance(600000);
        Assert.False(controller.Busy);
        Assert.False(controller.Drq);
        Assert.Equal(0x64, controller.Status);
        Assert.Equal(new long[] { 4, 91, 91 }, disk.Reads); // Nonmatching ID, matching ID, then its bad DATA field.
    }
    private static object? CachedTrack(Hd63463 controller, string field)
        => typeof(Hd63463).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(controller);

    private static Hd63463 PhysicalController(PhysicalDisk disk)
    {
        var controller = new Hd63463(_ => disk, 8000000);
        controller.Configure(0, 0, 100, rotationsPerMinute: 3000);
        controller.Advance(150);
        SpecifyRotatingController(controller);
        return controller;
    }

    private sealed class PhysicalDisk : IDiskSectors, IDisposable
    {
        internal IReadOnlyList<long> Order { get; set; } = [13, 4, 91];
        internal Dictionary<long, DiskSector> Sectors { get; } = new[] { (13L, 0), (4L, 1), (91L, 0), (7L, 2), (19L, 3) }
            .ToDictionary(pair => pair.Item1, pair => new DiskSector(pair.Item1, Enumerable.Repeat((byte)pair.Item1, 256).ToArray(), 0, 0, pair.Item2, true));
        internal bool Deferred { get; init; }
        internal List<Task> Pending { get; } = [];
        internal List<long> Reads { get; } = [];
        internal int TrackQueries { get; private set; }
        public int SectorSize => 256;
        public long SectorCount => 128;
        public long Cylinders => 1;
        public int Heads => 1;
        public int SectorsPerTrack => 4;
        public bool IsReadOnly => false;
        public long? FindSector(int cylinder, int head, int number) => throw new InvalidOperationException("Physical order must come from GetTrackSectors.");
        public IReadOnlyList<long> GetTrackSectors(int cylinder, int head) { TrackQueries++; return cylinder == 0 && head == 0 ? Order : []; }
        public void WriteSector(long index, ReadOnlySpan<byte> data) => Sectors[index] = Sectors[index] with { Data = data.ToArray() };
        public ValueTask<IDiskSector> ReadSectorAsync(long index, CancellationToken cancellationToken = default)
        {
            Reads.Add(index);
            if (!Deferred) return ValueTask.FromResult<IDiskSector>(Sectors[index]);
            var source = new DeferredPhysicalSector();
            Pending.Add(CompleteAsync());
            return new ValueTask<IDiskSector>(source, source.Version);
            async Task CompleteAsync()
            {
                try
                {
                    await Task.Delay(10, cancellationToken).ConfigureAwait(false);
                    source.SetResult(Sectors[index]);
                }
                catch (Exception error) { source.SetException(error); }
            }
        }
        public void Dispose() => Task.WhenAll(Pending).GetAwaiter().GetResult();
    }

    private sealed class DeferredPhysicalSector : IValueTaskSource<IDiskSector>
    {
        private ManualResetValueTaskSourceCore<IDiskSector> _source = new() { RunContinuationsAsynchronously = true };
        internal short Version => _source.Version;
        internal void SetResult(IDiskSector sector) => _source.SetResult(sector);
        internal void SetException(Exception error) => _source.SetException(error);
        public IDiskSector GetResult(short token) => _source.GetResult(token);
        public ValueTaskSourceStatus GetStatus(short token) => _source.GetStatus(token);
        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags) => _source.OnCompleted(continuation, state, token, flags);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DataCommandsUseThePhysicalPositionOfTheMatchingRecordedIdentifier(bool write)
    {
        using var disk = new Disk
        {
            ReadTransform = sector => sector with { Cylinder = 0x4321, Head = 7, Number = 3 - sector.Number }
        };
        var controller = Controller(_ => disk);
        var parameters = Transfer(1, 0x4321, 7, 1, 1);
        parameters[1] = 0; // Physical head zero; logical head seven is recorded in its IDs.
        var untouched = disk.Block(1);
        var expected = write ? Enumerable.Repeat((byte)0xa5, 256).ToArray() : disk.Block(2);
        Issue(controller, write ? (byte)0x87 : (byte)0x40, parameters);
        if (write) Write(controller, expected);
        else Assert.Equal(expected, Read(controller));
        Assert.Equal(0x60, controller.Status);
        Assert.Equal(expected, disk.Block(2));
        Assert.Equal(untouched, disk.Block(1));
        Assert.Equal(0, controller.SeekCount(0));
    }

    [Fact]
    public void CanonicalGeometryCannotSubstituteForAnAbsentRecordedIdentifier()
    {
        using var disk = new Disk { ReadTransform = sector => sector with { Number = 3 } };
        var controller = SearchController(disk, 1000000, 1);
        Issue(controller, 0x40, Transfer(1, 0, 0, 1, 1));
        WaitIdle(controller);
        Assert.False(controller.Drq);
        Assert.Equal(0x58, controller.ReadParameter());
        Assert.Equal(0, controller.ReadBlocks(0));
    }

    [Theory]
    [InlineData(0x60)]
    [InlineData(0x61)]
    public void IdentifierCommandsReturnRecordedLabelsDespiteBadData(byte command)
    {
        using var disk = new Disk
        {
            ReadTransform = sector => sector with
            {
                Cylinder = 0x4321,
                Head = 7,
                Number = 0x90 + sector.Number,
                IntegrityValid = false
            }
        };
        var controller = Controller(_ => disk);
        Issue(controller, command, [1, 0, 0, 1, 0, 2]);
        WaitDrq(controller);
        var identifiers = ReadAvailable(controller, 512);
        Assert.Equal(new byte[] { 0x43, 0x21, 7, 0x91, 0x43, 0x21, 7, 0x92 }, identifiers[..8]);
        Assert.Equal(0x60, controller.Status);
        Assert.False(disk.Disposed);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(65536, 0, 0)]
    [InlineData(0, 256, 0)]
    [InlineData(0, 0, 256)]
    public void IdentifierReadRejectsUnrepresentableLabelsInsteadOfTruncating(int cylinder, int head, int number)
    {
        using var disk = new Disk
        {
            ReadTransform = sector => sector with { Cylinder = cylinder, Head = head, Number = number }
        };
        var controller = Controller(_ => disk);
        Issue(controller, 0x60, [1, 0, 0, 0, 0, 1]);
        WaitIdle(controller);
        Assert.Equal(0x64, controller.Status);
        Assert.Equal(0x44, Results(controller, 2)[1]);
        Assert.False(controller.Drq);
    }

    [Theory]
    [InlineData(0x60)]
    [InlineData(0x61)]
    public void IdentifierMediaFailureBecomesControllerError(byte command)
    {
        using var disk = new Disk { ReadTransform = _ => throw new IOException() };
        var controller = Controller(_ => disk);
        Issue(controller, command, [1, 0, 0, 0, 0, 1]);
        WaitIdle(controller);
        Assert.Equal(0x64, controller.Status);
        Assert.Equal(0x44, Results(controller, 2)[1]);
        Assert.False(controller.Drq);
        Assert.False(disk.Disposed);
    }
}
