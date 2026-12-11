using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.LocalEmulationTests.Emulation.SegaEmu.GDROM;
[Collection("GD-ROM media")]
public sealed class GdRomCompatibilityTests
{
    [Theory]
    [InlineData(0u)]
    [InlineData(150u)]
    public void CddaReadFailurePreservesTheCurrentFad(uint fad)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        FieldInfo audio = typeof(GdRom).GetField("_cdda", flags)!;
        FieldInfo index = typeof(GdRom).GetField("_cddaIndex", flags)!;
        FieldInfo sector = typeof(GdRom).GetField("_sectorNumber", flags)!;
        object previousAudio = audio.GetValue(null)!;
        object previousIndex = index.GetValue(null)!;
        object previousSector = sector.GetValue(null)!;
        object owner = new();
        try
        {
            GdRom.Media.Mount(owner, [new(1, 1, 0, 151, true)],
                (_, _) => false, (_, data) => { data.Span.Fill(0xAB); return false; }, (_, _) => false);
            var state = new GdRom.Cdda { Status = GdRom.CddaStatus.Playing };
            state.CurrentAddress.Fad = fad;
            audio.SetValue(null, state);
            index.SetValue(null, 1176u);
            GdRom.ReadCddaSample(out int left, out int right);
            state = (GdRom.Cdda)audio.GetValue(null)!;
            Assert.Equal(fad, state.CurrentAddress.Fad);
            Assert.Equal(GdRom.CddaStatus.Terminated, state.Status);
            Assert.Equal(0, left);
            Assert.Equal(0, right);
        }
        finally
        {
            GdRom.Media.Unmount(owner);
            audio.SetValue(null, previousAudio);
            index.SetValue(null, previousIndex);
            sector.SetValue(null, previousSector);
        }
    }

    [Fact]
    public void GdRomDirectSectorsCompleteBeforeSubchannelNotificationAcrossTrackBoundary()
    {
        object owner = new();
        byte[] destination = new byte[3 * 2352 + 11];
        var addresses = new List<int>();
        var notifications = new List<int>();
        bool Transfer(int fad, Memory<byte> memory, byte pattern, bool success)
        {
            Assert.True(MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out var segment));
            Assert.Same(destination, segment.Array);
            Assert.Equal(5 + (fad - 150) * 2352, segment.Offset);
            addresses.Add(fad);
            memory.Span[..(success ? memory.Length : 31)].Fill(pattern);
            return success;
        }

        try
        {
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Media.Mount(owner, [new(1, 1, 150, 152, false), new(1, 2, 152, 153, true)], (fad, memory) => Transfer(fad, memory, 0xD4, true), (fad, memory) => Transfer(fad, memory, 0xA6, true), (fad, memory) => Transfer(fad, memory, 0xB5, fad != 151), fad =>
            {
                int start = 5 + (fad - 150) * 2352;
                byte pattern = fad == 150 ? (byte)0xB5 : fad == 151 ? (byte)0xD4 : (byte)0xA6;
                int dataLength = fad == 151 ? 2048 : 2352;
                Assert.All(destination.Skip(start).Take(dataLength), value => Assert.Equal(pattern, value));
                if (fad == 151)
                    Assert.All(destination.Skip(start + 2048).Take(304), value => Assert.Equal(0, value));
                notifications.Add(fad);
                return fad == 151 ? null : Enumerable.Repeat((byte)fad, 96).ToArray();
            });
            Assert.Equal(3u, RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Media.ReadSector(destination.AsMemory(5, 3 * 2352), 150, 3, 2352));
            Assert.Equal(new[] { 150, 151, 152 }, addresses);
            Assert.All(destination.Skip(5 + 2352).Take(2352), value => Assert.Equal(0, value));
            Assert.Equal(new[] { 150, 152 }, notifications);
            Assert.All(destination.Take(5).Concat(destination.Skip(5 + 3 * 2352)), value => Assert.Equal(0, value));
            var subchannel = (byte[])typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMedia).GetField("Subchannel", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(GdRom.Media)!;
            Assert.All(subchannel, value => Assert.Equal(152, value));
        }
        finally
        {
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Media.Unmount(owner);
        }
    }

    [Theory]
    [InlineData(848)]
    [InlineData(849)]
    [InlineData(854)]
    [InlineData(855)]
    public void GdRomPioLegacyStatesPreserveUnitsAndDoNotConsumeFollowingFields(int version)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Type type = typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom).GetNestedType("PioBuffer", System.Reflection.BindingFlags.NonPublic)!;
        object buffer = Activator.CreateInstance(type, nonPublic: true)!;
        var load = type.GetMethod("Deserialize", flags)!.CreateDelegate<Action<BinaryReader, int>>(buffer);
        var read = type.GetMethod("Read", flags)!.CreateDelegate<Func<ushort>>(buffer);
        using var state = new MemoryStream();
        using var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true);
        uint stored = version < 855 ? 6u : 5u;
        writer.Write(0); // NextState, unchanged enum encoding.
        writer.Write(0u);
        writer.Write(stored);
        int payloadSize = version < 849 ? 65536 : (int)stored;
        byte[] payload = new byte[payloadSize];
        for (int i = 0; i < Math.Min(payload.Length, 12); i++)
            payload[i] = (byte)(i + 1);
        writer.Write(payload);
        if (version >= 855)
            writer.Write((ushort)128);
        writer.Write(0x12345678u);
        writer.Flush();
        state.Position = 0;
        using var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true);
        load(reader, version);
        Assert.Equal(0x12345678u, reader.ReadUInt32());
        Assert.Equal(state.Length, state.Position);
        Assert.Equal(version < 855 ? 12u : 5u, (uint)type.GetProperty("Size", flags)!.GetValue(buffer)!);
        Assert.Equal(version < 855 ? (ushort)0 : (ushort)128, (ushort)type.GetField("PhaseLimit", flags)!.GetValue(buffer)!);
        Assert.Equal((ushort)0x0201, read());
        Assert.Equal((ushort)0x0403, read());
        Assert.Equal(version < 855 ? (ushort)0x0605 : (ushort)5, read());
        if (version < 855)
            Assert.Equal(version < 849 ? (ushort)0x0807 : (ushort)0, read());
    }

    [Theory]
    [InlineData(0u, true)]
    [InlineData(1u, true)]
    [InlineData(65536u, true)]
    [InlineData(65537u, false)]
    [InlineData(uint.MaxValue, false)]
    public void GdRomPioBufferRejectsOversizeAndStopsAtItsLogicalEnd(uint size, bool accepted)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Type type = typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom).GetNestedType("PioBuffer", System.Reflection.BindingFlags.NonPublic)!;
        object buffer = Activator.CreateInstance(type, nonPublic: true)!;
        var reset = type.GetMethod("ResetSize", flags)!.CreateDelegate<Func<uint, bool>>(buffer);
        var read = type.GetMethod("Read", flags)!.CreateDelegate<Func<ushort>>(buffer);
        var write = type.GetMethod("Write", flags)!.CreateDelegate<Action<ushort>>(buffer);
        Assert.Equal(accepted, reset(size));
        Assert.Equal(accepted ? size : 0u, (uint)type.GetProperty("Size", flags)!.GetValue(buffer)!);
        uint words = accepted ? (size + 1) / 2 : 0;
        for (uint i = 0; i < words; i++)
            write(0x1234);
        Assert.True((bool)type.GetProperty("AtEnd", flags)!.GetValue(buffer)!);
        write(0xffff);
        Assert.Equal((ushort)0, read());
        Assert.Equal(words, (uint)type.GetField("_index", flags)!.GetValue(buffer)!);
        Assert.True(reset(1));
        write(0x4321);
        Assert.Equal((ushort)0, read());
        Assert.Equal(1u, (uint)type.GetField("_index", flags)!.GetValue(buffer)!);
    }

    [Theory]
    [InlineData(0, 0, 0, 1176u)]
    [InlineData(1, 1234, -4321, 6u)]
    [InlineData(2, 0, 0, 4u)]
    [InlineData(3, 0, 0, 4u)]
    public void CddaMixerHonorsPlaybackStateWithoutConsumingStoppedAudio(int status, int left, int right, uint index)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var cdda = typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom).GetField("_cdda", flags)!;
        var cursor = typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom).GetField("_cddaIndex", flags)!;
        var sector = (short[])typeof(RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom).GetField("CddaSector", flags)!.GetValue(null)!;
        object previousCdda = cdda.GetValue(null)!;
        object previousCursor = cursor.GetValue(null)!;
        short[] previousSector = sector.ToArray();
        try
        {
            cdda.SetValue(null, new RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Cdda { Status = (RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.CddaStatus)status });
            cursor.SetValue(null, 4u);
            sector[4] = 1234;
            sector[5] = -4321;
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.ReadCddaSample(out int actualLeft, out int actualRight);
            Assert.Equal(left, actualLeft);
            Assert.Equal(right, actualRight);
            Assert.Equal(index, (uint)cursor.GetValue(null)!);
            if (status == 2)
            {
                cdda.SetValue(null, new RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Cdda { Status = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.CddaStatus.Playing });
                RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.ReadCddaSample(out actualLeft, out actualRight);
                Assert.Equal(1234, actualLeft);
                Assert.Equal(-4321, actualRight);
            }

            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.InvalidateCddaSector();
            Assert.Equal(1176u, (uint)cursor.GetValue(null)!);
        }
        finally
        {
            cdda.SetValue(null, previousCdda);
            cursor.SetValue(null, previousCursor);
            previousSector.CopyTo(sector, 0);
        }
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(1178u)]
    public void CddaRestoreRejectsOddOrOutOfRangeSampleIndices(uint index)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Media.SerializeAudioSamples(writer);
        byte[] previous = stream.ToArray();
        byte[] invalid = previous.ToArray();
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(invalid.AsSpan(invalid.Length - 4), index);
        try
        {
            using var reader = new BinaryReader(new MemoryStream(invalid));
            Assert.Throws<InvalidDataException>(() => RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Media.DeserializeAudioSamples(reader));
        }
        finally
        {
            using var reader = new BinaryReader(new MemoryStream(previous));
            RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRom.Media.DeserializeAudioSamples(reader);
        }
    }
}
