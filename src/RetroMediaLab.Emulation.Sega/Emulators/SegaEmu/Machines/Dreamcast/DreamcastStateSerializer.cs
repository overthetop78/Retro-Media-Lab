using RetroMediaLab.Chips.Dreamcast;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.Sega.Bba;
using RetroMediaLab.Chips.Controllers.Sega.GdRom;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.Controllers.Sega.Modem;
using RetroMediaLab.Chips.Dreamcast.Holly;
using RetroMediaLab.Chips.Memory.Flash;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class DreamcastStateSerializer
{
    internal static partial void Serialize(DreamcastStateWriter serializer)
    {
        BinaryWriter writer = serializer.Writer;
        AicaInterface.Serialize(writer, serializer.Rollback);
        HollySystemBus.Serialize(writer);
        DreamcastNvMemory.Serialize(writer);
        GdRomInterface.Serialize(writer);
        MapleConfiguration.SerializeDevices(writer);
        PvrCore.Serialize(writer, serializer.Rollback, serializer.DryRun);
        Sh4DreamcastRuntime.AddressSpace.SerializeRegisters(writer, serializer.Rollback);
        writer.Write(DreamcastOptions.EmulateBba.Value);
        if (DreamcastOptions.EmulateBba.Value)
            BroadbandAdapter.Serialize(writer);
        DreamcastModem.Serialize(writer);
        Sh4DreamcastRuntime.AddressSpace.SerializeTimerAndMmu(writer);
        GdRomMedia.Serialize(writer);
        DreamcastHost.RequireArcadeDevices().SerializeSystem(writer);
        writer.Write(DreamcastOptions.Broadcast.Value);
        writer.Write(DreamcastOptions.Cable.Value);
        writer.Write(DreamcastOptions.Region.Value);
        DreamcastHost.RequireArcadeDevices().SerializeCartridge(writer);
        DreamcastReios.Serialize(writer);
        writer.Write(0u);
        Debug.WriteLine($"Saved {(uint)serializer.Size} bytes");
    }

    internal static partial void Deserialize(DreamcastStateDeserializer deserializer)
    {
        BinaryReader reader = deserializer.Reader;
        int version = (int)deserializer.Version;
        Debug.WriteLine($"Loading state version {version}");

        AicaInterface.Deserialize(reader, version, deserializer.Rollback);
        HollySystemBus.Deserialize(reader, version);
        DreamcastNvMemory.Deserialize(reader);
        GdRomInterface.Deserialize(reader, version);
        MapleConfiguration.DeserializeDevices(reader, version, deserializer.Rollback);
        PvrCore.Deserialize(reader, version, deserializer.Rollback);
        Sh4DreamcastRuntime.AddressSpace.DeserializeRegisters(reader, version, deserializer.Rollback);
        DreamcastOptions.EmulateBba.Value = reader.ReadBoolean();
        BroadbandAdapter.Reset(true);
        if (DreamcastOptions.EmulateBba.Value)
            BroadbandAdapter.Deserialize(reader, version);
        DreamcastModem.Deserialize(reader, version);
        Sh4DreamcastRuntime.AddressSpace.DeserializeTimerAndMmu(reader, version);
        GdRomMedia.Deserialize(reader, version >= (int)DreamcastStateVersion.V46);
        DreamcastHost.RequireArcadeDevices().DeserializeSystem(reader, version);

        int broadcast = reader.ReadInt32();
        int cable = reader.ReadInt32();
        int region = reader.ReadInt32();
        if (broadcast is < 0 or > 4 || cable is < 0 or > 3 || region is < 0 or > 3)
            throw new DreamcastStateException("Invalid broadcast, cable or region");
        DreamcastOptions.Broadcast.Value = broadcast;
        DreamcastOptions.Cable.Value = cable;
        DreamcastOptions.Region.Value = region;

        DreamcastHost.RequireArcadeDevices().DeserializeCartridge(reader, version);
        DreamcastReios.Deserialize(reader, version);
        if (version >= (int)DreamcastStateVersion.V50)
        {
            uint achievementsSize = reader.ReadUInt32();
            if (achievementsSize > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new EndOfStreamException();
            reader.BaseStream.Seek(achievementsSize, SeekOrigin.Current);
        }
        Sh4DreamcastRuntime.Scheduler.RecomputeNext();
        Debug.WriteLine($"Loaded {(uint)deserializer.Size} bytes");
    }
}

internal sealed partial class DreamcastStateDeserializer
{
    internal DreamcastStateDeserializer(ReadOnlyMemory<byte> data, bool rollback = false)
        : this(OpenState(data), rollback, true)
    {
        Version = (DreamcastStateVersion)Reader.ReadInt32();
        if (Version < DreamcastStateVersion.V16)
            throw new DreamcastStateException("Unsupported version");
        if (Version > DreamcastStateVersion.Current)
            throw new DreamcastStateException("Version too recent");

        if (Version >= DreamcastStateVersion.V42 && DreamcastSettings.Platform.IsConsole)
        {
            uint ramSize = Reader.ReadUInt32();
            if (ramSize != DreamcastSettings.Platform.RamSize)
                throw new DreamcastStateException("Selected RAM Size doesn't match Save State");
        }
    }

    private static ReadOnlyMemory<byte> OpenState(ReadOnlyMemory<byte> data)
    {
        if (!data.Span.StartsWith("RASTATE\u0001"u8))
            return data;

        ReadOnlyMemory<byte> sectionData = data[8..];
        while (sectionData.Length > 8)
        {
            ReadOnlySpan<byte> header = sectionData.Span[..8];
            uint sectionSize = BinaryPrimitives.ReadUInt32LittleEndian(header[4..]);
            bool isMainMemory = header[..4].SequenceEqual("MEM "u8);
            sectionData = sectionData[8..];
            if (isMainMemory)
            {
                if (sectionSize <= sectionData.Length)
                    return sectionData[..(int)sectionSize];
                break;
            }
            sectionSize = unchecked(sectionSize + 7) & ~7u;
            if (sectionSize > sectionData.Length)
                break;
            sectionData = sectionData[(int)sectionSize..];
        }
        throw new DreamcastStateException("Can't find MEM section in RetroArch savestate");
    }
}

internal sealed partial class DreamcastStateWriter
{
    internal DreamcastStateWriter() : this(null, long.MaxValue, false)
    {
    }

    internal DreamcastStateWriter(Memory<byte>? data, long limit, bool rollback)
        : this(data, limit, rollback, true)
    {
        Writer.Write((int)DreamcastStateVersion.Current);
        if (DreamcastSettings.Platform.IsConsole)
            Writer.Write((uint)DreamcastSettings.Platform.RamSize);
    }
}
