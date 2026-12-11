using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.InteropServices;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu.GDROM;

[CollectionDefinition("GD-ROM media", DisableParallelization = true)]
public sealed class GdRomMediaCollection;

[Collection("GD-ROM media")]
public sealed unsafe class GdRomMediaTests
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [Theory]
    [InlineData(GdRomDiscType.CdDA)]
    [InlineData(GdRomDiscType.CdRom)]
    [InlineData(GdRomDiscType.CdRom_XA)]
    public void CdPhysicalProfilesExposeAllTracksAndActualSessionsAndLeadOut(GdRomDiscType type)
    {
        object owner = new();
        int reads = 0;
        bool Read(int fad, Memory<byte> data) { reads++; data.Span.Clear(); return true; }
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 150, 300, true), new(1, 2, 300, 450, true),
                new(2, 3, 45150, 45700, false)], Read, Read, Read, null, type);
            Assert.Equal(type, GdRom.Media.GetDiscType());
            uint* toc = stackalloc uint[102];
            GdRom.Media.GetToc(toc, 0);
            Assert.NotEqual(uint.MaxValue, toc[0]);
            Assert.NotEqual(uint.MaxValue, toc[1]);
            Assert.NotEqual(uint.MaxValue, toc[2]);
            Assert.Equal(45700u, BinaryPrimitives.ReverseEndianness(toc[101]) & 0x00ffffffu);
            GdRom.Media.GetToc(toc, 1);
            for (int i = 0; i < 102; i++) Assert.Equal(uint.MaxValue, toc[i]);
            byte* info = stackalloc byte[6];
            GdRom.Media.GetSessionInfo(info, 0);
            Assert.Equal((byte)2, info[2]);
            Assert.Equal(45700u, ((uint)info[3] << 16) | ((uint)info[4] << 8) | info[5]);
            GdRom.Media.GetSessionInfo(info, 2);
            Assert.Equal((byte)3, info[2]);
            Assert.Equal(45150u, ((uint)info[3] << 16) | ((uint)info[4] << 8) | info[5]);
            byte* sector = stackalloc byte[2048];
            Assert.Equal(0u, GdRom.Media.ReadSector(sector, 45700, 1, 2048, stopOnMiss: true));
            Assert.Equal(0, reads);
        }
        finally { GdRom.Media.Unmount(owner); }
    }

    [Fact]
    public void GdPhysicalProfileRetainsBothDensityTocsAndFixedLeadOut()
    {
        object owner = new();
        bool Read(int fad, Memory<byte> data) => true;
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 150, 300, false), new(1, 2, 300, 450, true),
                new(2, 3, 45150, 549300, false)], Read, Read, Read);
            Assert.Equal(GdRomDiscType.GdRom, GdRom.Media.GetDiscType());
            uint* toc = stackalloc uint[102];
            GdRom.Media.GetToc(toc, 0);
            Assert.NotEqual(uint.MaxValue, toc[0]);
            Assert.Equal(uint.MaxValue, toc[2]);
            Assert.Equal(450u, BinaryPrimitives.ReverseEndianness(toc[101]) & 0x00ffffffu);
            GdRom.Media.GetToc(toc, 1);
            Assert.Equal(uint.MaxValue, toc[0]);
            Assert.NotEqual(uint.MaxValue, toc[2]);
            Assert.Equal(549300u, BinaryPrimitives.ReverseEndianness(toc[101]) & 0x00ffffffu);
        }
        finally { GdRom.Media.Unmount(owner); }
    }

    [Fact]
    public void CompleteSectorsUseFinalMemoryAndMatchPointerReadsAcrossTracks()
    {
        foreach (int size in new[] { 2048, 2340, 2352 })
        {
            object owner = new();
            byte[] destination = Enumerable.Repeat((byte)0xCC, size * 4 + 16).ToArray();
            var transfers = new List<ArraySegment<byte>>();
            bool Read(int fad, Memory<byte> memory)
            {
                Assert.True(MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out var segment));
                transfers.Add(segment);
                for (int i = 0; i < memory.Length; i++) memory.Span[i] = Pattern(fad, i);
                return true;
            }
            try
            {
                GdRom.Media.Mount(owner, [new(1, 1, 150, 152, false), new(1, 2, 152, 154, true)], Read, Read, Read);
                Assert.Equal(4u, GdRom.Media.ReadSector(destination.AsMemory(7, size * 4), 150, 4, (uint)size));
                for (int sector = 0; sector < 4; sector++)
                {
                    byte[] expected = Enumerable.Range(0, size).Select(i => size == 2048 && sector >= 2 ? (byte)0 : Pattern(150 + sector, i + (size == 2340 ? 12 : 0))).ToArray();
                    Assert.Equal(expected, destination.AsSpan(7 + size * sector, size).ToArray());
                }
                Assert.All(destination.Take(7).Concat(destination.Skip(7 + size * 4)), value => Assert.Equal(0xCC, value));
                if (size != 2340)
                {
                    for (int i = 0; i < transfers.Count; i++)
                    {
                        Assert.Same(destination, transfers[i].Array);
                        Assert.Equal(7 + i * size, transfers[i].Offset);
                        Assert.Equal(size, transfers[i].Count);
                    }
                }
                byte[] pointerOutput = new byte[size * 4];
                fixed (byte* pointer = pointerOutput)
                    Assert.Equal(4u, GdRom.Media.ReadSector(pointer, 150, 4, (uint)size));
                Assert.Equal(destination.AsSpan(7, size * 4).ToArray(), pointerOutput);
            }
            finally { GdRom.Media.Unmount(owner); }
        }
    }

    [Fact]
    public void PartialRawFailuresNeverSubstituteUserDataAndPreserveStopDestination()
    {
        object owner = new();
        int dataReads = 0;
        bool Data(int fad, Memory<byte> memory)
        {
            dataReads++;
            memory.Span.Fill(0xD1);
            return fad == 150;
        }
        bool Incomplete(int fad, Memory<byte> memory)
        {
            memory.Span[..37].Fill(0xE2);
            return false;
        }
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 150, 152, false), new(1, 2, 152, 153, true)], Data, Incomplete, Incomplete,
                fad => fad == 150 ? Enumerable.Repeat((byte)0x96, 96).ToArray() : null);
            byte[] output = Enumerable.Repeat((byte)0xCC, 2352).ToArray();
            Assert.Equal(1u, GdRom.Media.ReadSector(output.AsMemory(), 150, 1, 2352));
            Assert.All(output, value => Assert.Equal(0, value));
            Assert.All(Subchannel(), value => Assert.Equal(0, value));
            Assert.Equal(0, dataReads);
            output.AsSpan().Fill(0xCC);
            fixed (byte* pointer = output)
                Assert.Equal(0u, GdRom.Media.ReadSector(pointer, 150, 1, 2352, stopOnMiss: true));
            Assert.All(output, value => Assert.Equal(0xCC, value));
            Assert.Equal(1u, GdRom.Media.ReadSector(output.AsMemory(0, 2340), 150, 1, 2340));
            Assert.All(output.Take(2340), value => Assert.Equal(0, value));
            Assert.Equal(0, dataReads);
            Assert.All(Subchannel(), value => Assert.Equal(0, value));
            foreach (uint fad in new uint[] { 151, 152 })
            {
                output.AsSpan().Fill(0xCC);
                GdRom.Media.ReadSector(output.AsMemory(), fad, 1, 2352);
                Assert.All(output, value => Assert.Equal(0, value));
                Assert.All(Subchannel(), value => Assert.Equal(0, value));
            }
            Assert.Equal(0, dataReads); // No raw failure may fall back to user data.
            GdRom.Media.Mount(owner, [new(1, 1, 150, 152, false)], Data, Incomplete,
                (_, memory) => { memory.Span.Fill(0xB4); return true; },
                fad => fad == 150 ? new byte[96] : null);
            GdRom.Media.ReadSector(output.AsMemory(), 151, 1, 2352);
            Assert.All(output, value => Assert.Equal(0xB4, value));
            Assert.All(Subchannel(), value => Assert.Equal(0, value));
        }
        finally { GdRom.Media.Unmount(owner); }
    }

    [Fact]
    public void HolesInvalidSizesAndRemovedMediaKeepZeroFillAndCounts()
    {
        object owner = new();
        int reads = 0;
        bool Read(int fad, Memory<byte> memory) { reads++; memory.Span.Fill((byte)fad); return true; }
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 150, 151, false), new(1, 2, 152, 153, true)], Read, Read, Read);
            byte[] data = new byte[2048 * 5];
            Assert.Equal(5u, GdRom.Media.ReadSector(data.AsMemory(), 149, 5, 2048));
            Assert.All(data.Take(2048), value => Assert.Equal(0, value));
            Assert.All(data.Skip(2048).Take(2048), value => Assert.Equal(150, value));
            Assert.All(data.Skip(4096), value => Assert.Equal(0, value));
            Assert.Equal(1, reads);
            byte[] invalid = Enumerable.Repeat((byte)0xFF, 512).ToArray();
            Assert.Equal(1u, GdRom.Media.ReadSector(invalid.AsMemory(), 150, 1, 512));
            Assert.All(invalid, value => Assert.Equal(0, value));
            Assert.Equal(1, reads);
            GdRom.Media.Unmount(owner);
            data.AsSpan().Fill(0xFF);
            Assert.Equal(5u, GdRom.Media.ReadSector(data.AsMemory(), 149, 5, 2048));
            Assert.All(data, value => Assert.Equal(0, value));
        }
        finally { GdRom.Media.Unmount(owner); }
    }

    [Fact]
    public void FadStopAndCapacityChecksPreserveUntouchedBytes()
    {
        object owner = new();
        int reads = 0;
        bool Read(int fad, Memory<byte> memory) { reads++; memory.Span.Fill(0x5A); return true; }
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 549299, 549301, false)], Read, Read, Read);
            byte[] output = Enumerable.Repeat((byte)0xCC, 4096).ToArray();
            fixed (byte* pointer = output)
                Assert.Equal(1u, GdRom.Media.ReadSector(pointer, 549299, 2, 2048, stopOnMiss: true));
            Assert.All(output.Take(2048), value => Assert.Equal(0x5A, value));
            Assert.All(output.Skip(2048), value => Assert.Equal(0xCC, value));
            Assert.Equal(1, reads);
            Assert.Throws<ArgumentOutOfRangeException>(() => GdRom.Media.ReadSector(output.AsMemory(), 150, uint.MaxValue, 2352));
            Assert.Throws<ArgumentOutOfRangeException>(() => GdRom.Media.ReadSector(output.AsMemory(0, 2047), 150, 1, 2048));
            Assert.Equal(1, reads);
            GdRom.Media.Unmount(owner);
            output.AsSpan().Fill(0xCC);
            fixed (byte* pointer = output)
                Assert.Equal(0u, GdRom.Media.ReadSector(pointer, 150, 2, 2048, stopOnMiss: true));
            Assert.All(output, value => Assert.Equal(0xCC, value));
        }
        finally { GdRom.Media.Unmount(owner); }
    }

    [Fact]
    public void DmaFillPassesItsCacheAndUpdatesSectorCountersOnce()
    {
        Type type = typeof(GdRom).GetNestedType("DmaBuffer", BindingFlags.NonPublic)!;
        Type parametersType = typeof(GdRom).GetNestedType("ReadParameters", BindingFlags.NonPublic)!;
        object cache = Activator.CreateInstance(type, true)!;
        byte[] array = (byte[])type.GetField("_cache", Hidden)!.GetValue(cache)!;
        object parameters = Activator.CreateInstance(parametersType)!;
        parametersType.GetField("StartSector", Hidden)!.SetValue(parameters, 150u);
        parametersType.GetField("RemainingSectors", Hidden)!.SetValue(parameters, 2u);
        parametersType.GetField("SectorType", Hidden)!.SetValue(parameters, 2048u);
        int reads = 0;
        object owner = new();
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 150, 152, false)], (fad, memory) =>
            {
                Assert.True(MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out var segment));
                Assert.Same(array, segment.Array);
                Assert.Equal(reads * 2048, segment.Offset);
                Assert.Equal(2048, segment.Count);
                reads++;
                memory.Span.Fill((byte)fad);
                return true;
            }, (_, _) => false, (_, _) => false);
            object?[] arguments = [parameters];
            type.GetMethod("Fill", Hidden)!.Invoke(cache, arguments);
            Assert.Equal(2, reads);
            Assert.Equal(152u, parametersType.GetField("StartSector", Hidden)!.GetValue(arguments[0]));
            Assert.Equal(0u, parametersType.GetField("RemainingSectors", Hidden)!.GetValue(arguments[0]));
            Assert.Equal(4096u, type.GetField("_size", Hidden)!.GetValue(cache));
            type.GetMethod("Fill", Hidden)!.Invoke(cache, arguments);
            Assert.Equal(2, reads);
            Assert.All(array.Take(2048), value => Assert.Equal(150, value));
            Assert.All(array.Skip(2048).Take(2048), value => Assert.Equal(151, value));
        }
        finally { GdRom.Media.Unmount(owner); }
    }

    private static byte Pattern(int fad, int offset) => (byte)((fad + offset) % 251);
    private static byte[] Subchannel() => ((byte[])typeof(GdRomMedia).GetField("Subchannel", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(GdRom.Media)!).ToArray();
}
