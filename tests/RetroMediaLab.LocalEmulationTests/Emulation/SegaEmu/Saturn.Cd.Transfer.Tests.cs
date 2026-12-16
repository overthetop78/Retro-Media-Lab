using System.IO;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;
public sealed partial class SaturnCdTransferTests
{
    [Theory]
    [InlineData(0x18u, 0x10u, 0)]
    [InlineData(0x1Cu, 0x12u, 0)]
    [InlineData(0x20u, 0x14u, 0)]
    [InlineData(0x24u, 0x16u, 2)]
    public void YgrHostMailboxMirrorsPreserveCommandsAndResponses(
        uint host, uint local, int expectedInterrupts)
    {
        int interrupts = 0;
        var chip = new Ygr019a(() => interrupts++, () => { }, static _ => { });
        var bus = new SaturnYgrBus(chip, _ => 0, (_, _) => { });
        bus.ABusWriteWord(0x05800000 + host, 0x1234);
        Assert.Equal(0x1234, bus.Sh1ReadWord(0x0A000000 + local));
        bus.ABusWriteWord(0x05800002 + host, 0xABCD);
        Assert.Equal(0xABCD, chip.LocalReadWord(local));
        Assert.Equal(expectedInterrupts, interrupts);
        bus.Sh1WriteWord(0x0A000000 + local, 0x5678);
        Assert.Equal(0x5678, bus.ABusReadWord(0x05800000 + host));
        Assert.Equal(0x5678, bus.ABusReadWord(0x05800002 + host));
        Assert.Equal(0x56785678u, bus.ABusReadLong(0x05800000 + host));
        if (local == 0x16)
            Assert.Equal(3, chip.LocalReadWord(4));
    }

    [Fact]
    public void YgrSaturnBusPreservesMpegRoutingAndIncompleteLongAccesses()
    {
        uint readAddress = 0, writeAddress = 0;
        ushort written = 0;
        var chip = new Ygr019a(() => { }, () => { }, static _ => { });
        var bus = new SaturnYgrBus(chip,
            address => { readAddress = address; return 0xA55A; },
            (address, value) => { writeAddress = address; written = value; });
        Assert.Equal(0xA55A, bus.Sh1ReadWord(0x0A100010));
        Assert.Equal(0x0A100010u, readAddress);
        bus.Sh1WriteWord(0x0A100012, 0x1234);
        Assert.Equal(0x0A100012u, writeAddress);
        Assert.Equal(0x1234, written);
        Assert.Equal(0u, bus.Sh1ReadLong(0x0A100010));
        bus.Sh1WriteLong(0x0A100012, 0xFFFFFFFF);
        Assert.Equal(0x1234, written);
        bus.Sh1WriteWord(0x0A000008, 0xFFFF);
        Assert.Equal(3, bus.Sh1ReadWord(0x0A000008));
        bus.Sh1WriteWord(0x0A00000C, 0xBEEF);
        Assert.Equal(3, chip.Register0C);
    }

    [Fact]
    public void YgrWaitWindowsAndFifoWordOrderingRemainUnchanged()
    {
        var chip = new Ygr019a(() => { }, () => { }, static _ => { });
        var bus = new SaturnYgrBus(chip, _ => 0, (_, _) => { });
        bus.Sh1WriteWord(0x0A000002, 7);
        Assert.True(bus.CheckABusWait(0x05800000, 1));
        Assert.True(bus.CheckABusWait(0x05800002, 2));
        Assert.False(bus.CheckABusWait(0x05800004, 1));
        Assert.False(bus.CheckABusWait(0x05801000, 1));
        bus.ABusWriteLong(0x05800000, 0x1234ABCD);
        Assert.False(bus.CheckABusWait(0x05800000, 2));
        Assert.Equal(0x1234ABCDu, bus.ABusReadLong(0x05800000));
        Assert.True(bus.CheckABusWait(0x05800000, 1));
        bus.Sh1WriteWord(0x0A000002, 3);
        bus.ABusWriteWord(0x05800000, 0x5AA5);
        bus.Sh1WriteWord(0x0A000002, 3);
        Assert.Equal(0x5AA5, bus.ABusReadWord(0x05800000));
    }

    [Fact]
    public void YgrInterruptSignalsAndHirqAcknowledgementPreservePendingBits()
    {
        int cdInterrupts = 0;
        var chip = new Ygr019a(() => { }, () => cdInterrupts++, static _ => { });
        var bus = new SaturnYgrBus(chip, _ => 0, (_, _) => { });
        bus.Sh1WriteWord(0x0A00000A, 0xFFFF);
        Assert.Equal(0, bus.ABusReadWord(0x0580000E));
        Assert.Equal(0x70, bus.Sh1ReadWord(0x0A00000A));
        chip.CdIrq(0x10);
        Assert.Equal(1, cdInterrupts);
        bus.Sh1WriteWord(0x0A000006, 0);
        chip.CdIrq(1);
        Assert.Equal(1, cdInterrupts);
        bus.Sh1WriteWord(0x0A00001E, 0x1234);
        bus.ABusWriteWord(0x0580000A, 0xFFFB);
        Assert.Equal(0x1230, bus.ABusReadWord(0x05800008));
        Assert.Equal(0x12301230u, bus.ABusReadLong(0x05800008));
        bus.ABusWriteLong(0x0580000C, 0xABCD5678);
        Assert.Equal(0x5678, bus.ABusReadWord(0x0580000C));
    }

    private sealed class InterruptScuBus : IScuBus
    {
        public byte ReadByte(uint address) => 0;
        public ushort ReadWord(uint address) => 0;
        public uint ReadLong(uint address) => 0;
        public void WriteByte(uint address, byte value) { }
        public void WriteWord(uint address, ushort value) { }
        public void WriteLong(uint address, uint value) { }
        public void NotifyMemoryWrite(uint address, uint length) { }
        public void RaiseInterrupt(int vector, int level) { }
        public bool CheckWait(uint address, int size) => false;
    }

    [Fact]
    public void YgrHostLevelUsesExistingScuCdAcknowledgement()
    {
        var scu = new Scu(new InterruptScuBus(), false);
        try
        {
            scu.Reset();
            var chip = new Ygr019a(() => { }, () => { }, scu.SetCdInterruptLine);
            chip.LocalWriteWord(0x1E, 1);
            Assert.Equal(0u, scu.ReadLong(0xA4) & 0x10000);
            chip.HostWriteWord(0x0C, 1);
            Assert.Equal(0x10000u, scu.ReadLong(0xA4) & 0x10000);
            chip.HostWriteWord(8, 0);
            scu.WriteLong(0xA4, 0xFFFEFFFF);
            scu.WriteLong(0xA8, 1);
            Assert.Equal(0u, scu.ReadLong(0xA4) & 0x10000);
            chip.LocalWriteWord(0x1E, 1);
            Assert.Equal(0x10000u, scu.ReadLong(0xA4) & 0x10000);
            chip.Reset();
            scu.WriteLong(0xA4, 0xFFFEFFFF);
            scu.WriteLong(0xA8, 1);
            Assert.Equal(0u, scu.ReadLong(0xA4) & 0x10000);
        }
        finally { scu.Dispose(); }
    }

    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Put(object target, string field, object value) => target.GetType().GetField(field, Flags)!.SetValue(target, value);
    private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Flags)!.GetValue(target)!;
    private static object? Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Flags)!.Invoke(target, args);
    private sealed class Sh1 : ISh7034
    {
        public ushort Iprb => 0;
        public bool DmaChannel0TransferActive => true;
        public uint DmaChannel0Destination { get; set; }
        public ushort DmaChannel0WordCount { get; set; }

        public int Completed;
        public void CompleteDmaChannel0Transfer() => Completed++;
        public void Initialize()
        {
        }

        public void ExecuteDma(int cycles)
        {
        }

        public void RunOnchipCycles(int cycles, ISerialDevice device)
        {
        }

        public void SetOutputEnableFallingEdge()
        {
        }

        public void SetStart(bool state)
        {
        }

        public void AssertTioca(int c)
        {
        }

        public void AssertTiocb(int c)
        {
        }

        public byte Read8(uint a) => 0;
        public ushort Read16(uint a) => 0;
        public uint Read32(uint a) => 0;
        public void Write8(uint a, byte v)
        {
        }

        public void Write16(uint a, ushort v)
        {
        }

        public void Write32(uint a, uint v)
        {
        }
    }

    private sealed class Fixture : IDisposable
    {
        public readonly byte[] Raw = Enumerable.Range(0, 2448).Select(i => (byte)(i * 13 + 3)).ToArray();
        public readonly SaturnCdBlock Block;
        public readonly SaturnCdBlockState Area = new();
        public readonly Sh1 Chip = new();
        public readonly SaturnMemory Memory = new();
        public readonly SaturnCdDrive Drive;
        public readonly Ygr019a Ygr;
        public Action? OnCdInterrupt;
        public readonly SaturnCdDriveState State;
        public bool Valid = true;
        public int Reads;
        public List<byte[]> Audio = [];
        public Fixture()
        {
            SaturnCdInterface media = new(0, "synthetic", _ => 0, () =>
            {
            }, () => 0, _ => 0, _ => 0, (fad, buffer) =>
            {
                Reads++;
                Raw.CopyTo(buffer);
                return Valid ? 2448 : 0;
            }, _ =>
            {
            });
            Block = new(new([media], media, _ =>
            {
            }, () =>
            {
            }, (_, _) => 0, () =>
            {
            }, (_, _) => 0, () =>
            {
            }, _ =>
            {
            }, _ =>
            {
            }, _ =>
            {
            }, () =>
            {
            }, _ =>
            {
            }));
            Area.CdInterface = media;
            Area.CdDeviceOutput = Area.Filters[0];
            Area.GetSectorSize = 2048;
            Area.FreeBlockCount = 200;
            foreach (var b in Area.Blocks)
                b.Size = -1;
            Area.Partitions[0].Size = -1;
            Put(Block, "_area", Area);
            Ygr = new(() =>
            {
            }, () => OnCdInterrupt?.Invoke(), static _ => { });
            Drive = new(Block, Chip, Memory, Ygr, buffer => Audio.Add(buffer.ToArray()));
            State = Get<SaturnCdDriveState>(Drive, "_drive");
            State.NumTracks = 1;
            State.DiscFad = 150;
            SetFad(ref State.Tracks[0], 150);
            SetFad(ref State.Tracks[1], 10000);
        }

        public void Dispose() => Block.Dispose();
    }

    [Fact]
    public void DriveResetOnlyResetsCommunicationAndKeepsChipState()
    {
        var f = new Fixture();
        try
        {
            f.Ygr.LocalWriteWord(0x18, 0xFFFF);
            f.Ygr.HostWriteWord(0x24, 0x1234);
            f.Ygr.LocalWriteWord(0, 0xABCD);
            var previous = f.State;
            f.Drive.Reset();
            Assert.NotSame(previous, Get<SaturnCdDriveState>(f.Drive, "_drive"));
            Assert.Equal(0x3F, f.Ygr.LocalReadWord(0x18));
            Assert.Equal(0x1234, f.Ygr.LocalReadWord(0x16));
            Assert.Equal(0xABCD, f.Ygr.LocalReadWord(0));
            Assert.Equal("Reset", Get<object>(f.Drive, "_communication").ToString());
        }
        finally { f.Dispose(); }
    }

    [Fact]
    public void SectorCompletionSignalsCdAfterDmaAndReadAheadWithoutChangingPayload()
    {
        var f = new Fixture();
        try
        {
            f.Chip.DmaChannel0WordCount = 1218;
            f.Ygr.LocalWriteWord(0x0A, 0x10);
            uint readAhead = 0;
            int callbacks = 0;
            f.Area.CdInterface = f.Area.CdInterface! with { ReadAheadFad = fad => readAhead = fad };
            f.OnCdInterrupt = () =>
            {
                callbacks++;
                Assert.Equal(1, f.Chip.Completed);
                Assert.Equal(151u, f.State.DiscFad);
                Assert.Equal(151u, readAhead);
            };
            Call(f.Drive, "DoDataRead");
            Assert.Equal(1, callbacks);
            Assert.Equal(0x10, f.Ygr.LocalReadWord(6));
            for (int i = 0; i < 1218; i++)
                Assert.Equal((ushort)((f.Raw[12 + i * 2] << 8) | f.Raw[13 + i * 2]),
                    BitConverter.ToUInt16(f.Memory.Sh1Dram[(i * 2)..]));
        }
        finally { f.Dispose(); }
    }

    private static void SetFad(ref SaturnCdInterface.Toc10Entry entry, int fad)
    {
        static byte Bcd(int v) => (byte)((v / 10 << 4) | (v % 10));
        entry.PointMinute = Bcd(fad / 4500);
        entry.PointSecond = Bcd(fad / 75 % 60);
        entry.PointFrame = Bcd(fad % 75);
    }

    [Theory]
    [InlineData(2048, 1, 16)]
    [InlineData(2048, 2, 24)]
    [InlineData(2336, 2, 16)]
    [InlineData(2340, 1, 12)]
    [InlineData(2352, 2, 0)]
    public void ReadUnfilteredSectorCopiesExactlyTheSelectedWindow(int size, int mode, int offset)
    {
        var f = new Fixture();
        try
        {
            byte[] sync = [0, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 0];
            sync.CopyTo(f.Raw, 0);
            f.Raw[15] = (byte)mode;
            f.Raw[18] = 0x20;
            f.Area.GetSectorSize = (uint)size;
            var partition = (SaturnCdBlockState.Partition)Call(f.Block, "ReadUnfilteredSector", 150u)!;
            var block = partition.Blocks[0]!;
            Assert.Equal(size, block.Size);
            Assert.Equal(size, partition.Size);
            Assert.Equal((byte)1, partition.BlockCount);
            Assert.Equal(f.Raw.AsSpan(offset, size).ToArray(), block.Data.AsSpan(0, size).ToArray());
            Assert.Equal(mode == 2, block.IsMode2);
            if (mode == 2)
                Assert.Equal(0x20, block.Submode);
        }
        finally
        {
            f.Dispose();
        }
    }

    [Fact]
    public void FailedReadAndFullPartitionDoNotAllocateABlock()
    {
        var f = new Fixture();
        try
        {
            f.Valid = false;
            Assert.Null(Call(f.Block, "ReadUnfilteredSector", 150u));
            Assert.Equal(200u, f.Area.FreeBlockCount);
            f.Valid = true;
            f.Area.Partitions[0].BlockCount = 200;
            Assert.Null(Call(f.Block, "ReadUnfilteredSector", 150u));
            Assert.Equal(1, f.Reads);
            Assert.Equal(200u, f.Area.FreeBlockCount);
        }
        finally
        {
            f.Dispose();
        }
    }

    [Theory]
    [InlineData(0x7FFFEu, 2, true, true)]
    [InlineData(0u, 1218, true, true)]
    [InlineData(0x7FFC0u, 1218, true, true)]
    [InlineData(0u, 1219, true, false)]
    [InlineData(1u, 2, true, false)]
    [InlineData(0u, 2, false, false)]
    public void DriveDmaChecksSourceAndAlignmentAndWrapsPhysicalRam(uint destination, int words, bool valid, bool complete)
    {
        var f = new Fixture();
        try
        {
            f.Chip.DmaChannel0Destination = destination;
            f.Chip.DmaChannel0WordCount = (ushort)words;
            f.Valid = valid;
            f.Memory.Sh1Dram.Fill(0xCC);
            Call(f.Drive, "DoDataRead");
            Assert.Equal(complete ? 1 : 0, f.Chip.Completed);
            Assert.Equal(151u, f.State.DiscFad);
            if (complete)
            {
                for (int i = 0; i < words; i++)
                {
                    int p = (int)((destination + (uint)(i * 2)) & 0x7FFFF);
                    Assert.Equal((ushort)((f.Raw[12 + i * 2] << 8) | f.Raw[13 + i * 2]), BitConverter.ToUInt16(f.Memory.Sh1Dram[p..]));
                }
            }
            else
                Assert.True(f.Memory.Sh1Dram.IndexOfAnyExcept((byte)0xCC) < 0);
        }
        finally
        {
            f.Dispose();
        }
    }

    [Fact]
    public void TocUsesOnlyTracksAndLeadOutForOneToNinetyNineTracks()
    {
        var f = new Fixture();
        try
        {
            for (int count = 1; count <= 99; count++)
            {
                f.State.NumTracks = count;
                f.State.NumTocEntries = count + 3;
                for (int i = 0; i <= count; i++)
                    SetFad(ref f.State.Tracks[i], 150 + i * 100);
                Assert.Equal(1, Call(f.Drive, "Toc10GetTrack", 0));
                for (int i = 0; i < count; i++)
                {
                    Assert.Equal(i + 1, Call(f.Drive, "Toc10GetTrack", 150 + i * 100));
                    Assert.Equal(i + 1, Call(f.Drive, "Toc10GetTrack", 249 + i * 100));
                }

                Assert.Equal(0, Call(f.Drive, "Toc10GetTrack", 150 + count * 100));
            }
        }
        finally
        {
            f.Dispose();
        }
    }

    [Fact]
    public void LastTocEntryIsTransmittedBeforeTheIdleStatus()
    {
        var f = new Fixture();
        try
        {
            f.State.NumTocEntries = 2;
            f.State.Toc[0] = new() { Point = 0xA0, PointMinute = 1 };
            f.State.Toc[1] = new() { ControlAddress = 0x41, TrackNumber = 0x21, Point = 0xA2,
                Minute = 1, Second = 2, Frame = 3, Zero = 4, PointMinute = 5, PointSecond = 6, PointFrame = 7 };
            Call(f.Drive, "DoToc");
            Assert.Equal(0x04, f.State.StateData[0]);
            Assert.Equal(0xA0, f.State.StateData[3]);
            Call(f.Drive, "DoToc");
            Assert.Equal(new byte[] { 4, 0x41, 0x21, 0xA2, 1, 2, 3, 4, 5, 6, 7 }, f.State.StateData[..11]);
            int sum = f.State.StateData.Take(11).Sum(value => value);
            Assert.Equal((byte)~sum, f.State.StateData[11]);
            Assert.Equal(2, f.State.TocEntry);
            Call(f.Drive, "DoToc");
            Assert.Equal(0x46, f.State.StateData[0]);
            Assert.Equal(2, f.State.TocEntry);
        }
        finally { f.Dispose(); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FailedAudioReadDoesNotPublishGarbageAndStillAdvancesTheDrive(bool valid)
    {
        var f = new Fixture();
        try
        {
            f.Valid = valid;
            f.State.State.CurrentOperation = 0x34;
            uint readAhead = 0;
            f.Area.CdInterface = f.Area.CdInterface! with { ReadAheadFad = fad => readAhead = fad };
            Call(f.Drive, "ContinueCommand");
            Assert.Equal(151u, f.State.DiscFad);
            Assert.Equal(151u, readAhead);
            if (valid) Assert.Equal(f.Raw, Assert.Single(f.Audio));
            else Assert.Empty(f.Audio);
        }
        finally { f.Dispose(); }
    }

    [Theory]
    [InlineData(2352)]
    [InlineData(2448)]
    [InlineData(2351)]
    [InlineData(2449)]
    public void EmptyDriveClearsTheWholeAcceptedFrame(int size)
    {
        byte[] destination = Enumerable.Repeat((byte)0xCD, size).ToArray();
        bool valid = size is 2352 or 2448;
        Assert.Equal(valid ? 1 : 0, SaturnDiscDrive.Empty.ReadSectorFad(150, destination));
        Assert.All(destination, value => Assert.Equal(valid ? (byte)0 : (byte)0xCD, value));
    }

    [Theory]
    [InlineData(2352, false)]
    [InlineData(2448, false)]
    [InlineData(2352, true)]
    [InlineData(2448, true)]
    [InlineData(2351, false)]
    [InlineData(2449, false)]
    public void MediaDriveHonorsRequestedFrameSizeAndReportsReadFailures(int length, bool fail)
    {
        var drive = new SaturnDiscDrive();
        var disc = new Disc { FailRead = fail };
        try
        {
            Put(drive, "_disc", disc);
            Put(drive, "_starts", new long[] { 150 });
            byte[] output = Enumerable.Repeat((byte)0xCD, length).ToArray();
            bool valid = length is 2352 or 2448;
            Assert.Equal(valid && !fail ? 1 : 0, drive.Media.ReadSectorFad(150, output));
            Assert.Equal(valid ? length : 0, disc.RawLength);
            Assert.All(output, value => Assert.Equal(valid ? (fail ? (byte)0 : (byte)0x5A) : (byte)0xCD, value));
            Assert.Equal(0, disc.SubchannelReads);
        }
        finally { drive.Media.Deinitialize(); }
    }

    [Theory]
    [InlineData(96, false)]
    [InlineData(96, true)]
    [InlineData(95, false)]
    public void MediaDriveSubchannelReportsFailureWithoutStaleBytes(int length, bool fail)
    {
        var drive = new SaturnDiscDrive();
        var disc = new Disc { FailRead = fail };
        try
        {
            Put(drive, "_disc", disc);
            Put(drive, "_starts", new long[] { 150 });
            byte[] output = Enumerable.Repeat((byte)0xCD, length).ToArray();
            Assert.Equal(length == 96 && !fail ? 1 : 0, drive.Media.ReadSubchannelFad!(150, output));
            Assert.Equal(length == 96 ? 1 : 0, disc.SubchannelReads);
            Assert.All(output, value => Assert.Equal(length == 96 ? (fail ? (byte)0 : (byte)0xA5) : (byte)0xCD, value));
        }
        finally { drive.Media.Deinitialize(); }
    }

    private sealed class Disc : IEmulationOpticalDisc
    {
        public int Disposed;
        public bool FailRead;
        public int RawLength;
        public int SubchannelReads;
        public ValueTask ReadRawSectorAsync(int index, long sector, uint fad, Memory<byte> output, CancellationToken token = default)
        {
            RawLength = output.Length;
            output.Span.Fill(0x5A);
            return FailRead ? ValueTask.FromException(new IOException("Test read failure")) : ValueTask.CompletedTask;
        }
        public ValueTask ReadFrameSubchannelAsync(int index, long sector, uint fad, Memory<byte> output, CancellationToken token = default)
        {
            SubchannelReads++;
            output.Span.Fill(0xA5);
            return FailRead ? ValueTask.FromException(new IOException("Test subchannel failure")) : ValueTask.CompletedTask;
        }

        public Action? OnDispose;
        public IReadOnlyList<IEmulationOpticalTrack> Tracks => [];
        public string FormatId => "synthetic";
        public bool IsBinCue => false;
        public bool AudioBigEndian => true;
        public Task PrecacheAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public ValueTask ReadStoredSectorAsync(int index, long sector, Memory<byte> output, CancellationToken token = default) => ValueTask.CompletedTask;
        public ValueTask<byte[]?> ReadSubchannelAsync(int index, long sector, CancellationToken token = default) => new((byte[]?)null);
        public void Dispose() { Disposed++; OnDispose?.Invoke(); }
    }

    [Fact]
    public void UnmountClearsTocBeforeDisposingAndDoesNotReturnStaleEntries()
    {
        var drive = new SaturnDiscDrive();
        var disc = new Disc();
        try
        {
            Put(drive, "_disc", disc);
            Put(drive, "_starts", new long[] { 150 });
            Array.Fill(Get<uint[]>(drive, "_toc"), 0x12345678u);
            var toc10 = Get<SaturnCdInterface.Toc10Entry[]>(drive, "_toc10");
            toc10[0].Point = 0xA0;
            toc10[1].Point = 0xA2;
            Put(drive, "_toc10Count", 2);
            uint[] shortDestination = Enumerable.Repeat(0xDEADBEEFu, 101).ToArray();
            Assert.Equal(0, drive.Media.ReadToc(shortDestination));
            Assert.All(shortDestination, value => Assert.Equal(0xDEADBEEFu, value));
            uint[] destination = new uint[102];
            Assert.Equal(408, drive.Media.ReadToc(destination));
            Assert.All(destination, value => Assert.Equal(0x12345678u, value));
            Assert.Equal(0, drive.Media.ReadToc10(new SaturnCdInterface.Toc10Entry[1]));
            var ten = new SaturnCdInterface.Toc10Entry[3];
            ten[2].Point = 0xCC;
            Assert.Equal(2, drive.Media.ReadToc10(ten));
            Assert.Equal(0xA0, ten[0].Point);
            Assert.Equal(0xA2, ten[1].Point);
            Assert.Equal(0xCC, ten[2].Point);
            disc.OnDispose = () =>
            {
                Assert.Empty(Get<long[]>(drive, "_starts"));
                Assert.Equal(0, Get<int>(drive, "_toc10Count"));
                Assert.All(Get<uint[]>(drive, "_toc"), value => Assert.Equal(uint.MaxValue, value));
                Assert.All(toc10, value => Assert.Equal((byte)0, value.Point));
            };
            drive.Media.Deinitialize();
            Assert.Equal(1, disc.Disposed);
            Array.Fill(destination, 0xDEADBEEF);
            Assert.Equal(0, drive.Media.ReadToc(destination));
            Assert.All(destination, value => Assert.Equal(0xDEADBEEFu, value));
            Assert.Equal(0, drive.Media.ReadToc10(ten));
        }
        finally { drive.Media.Deinitialize(); }
    }
}
