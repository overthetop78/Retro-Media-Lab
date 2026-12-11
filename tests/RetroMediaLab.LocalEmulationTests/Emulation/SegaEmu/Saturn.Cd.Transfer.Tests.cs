using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.Controllers.Sega.YGR;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu;
public sealed class SaturnCdTransferTests
{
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
        public readonly SaturnCdDriveState State;
        public bool Valid = true;
        public int Reads;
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
            Ygr ygr = new(_ => 0, (_, _) =>
            {
            }, () => 0, (_, _) =>
            {
            });
            Drive = new(Block, Chip, Memory, ygr, _ =>
            {
            });
            State = Get<SaturnCdDriveState>(Drive, "_drive");
            State.NumTracks = 1;
            State.DiscFad = 150;
            SetFad(ref State.Tracks[0], 150);
            SetFad(ref State.Tracks[1], 10000);
        }

        public void Dispose() => Block.Dispose();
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
}
