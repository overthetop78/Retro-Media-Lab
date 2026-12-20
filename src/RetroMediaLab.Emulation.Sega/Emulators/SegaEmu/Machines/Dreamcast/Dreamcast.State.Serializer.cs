using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Chips.Memory.Flash;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class DreamcastStateSerializer
{
    private static ReadOnlySpan<byte> PendingAudioTag => "RMLPCM01"u8;

    internal static partial void Serialize(DreamcastStateWriter serializer)
    {
        BinaryWriter writer = serializer.Writer;
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SerializeStatePrefix(writer, serializer.Rollback);
        DreamcastMapleVmu.SerializeTone(writer);
        GdRom.Media.SerializeAudioSamples(writer);
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SerializeStateSuffix(writer);
        DreamcastEmulator.Instance.Holly.Serialize(writer);
        DreamcastFirmwareStorage.Serialize(writer);
        GdRomFirmware.Serialize(writer);
        MapleMachine.SerializeDevices(writer, DreamcastEmulator.Instance.Holly.CaptureMapleDma);
        DreamcastEmulator.Instance.Holly.GraphicsSerialize(writer, serializer.Rollback, serializer.DryRun);
        DreamcastBoard.Instance.Sh4.SerializeRegisters(writer, serializer.Rollback);
        writer.Write(DreamcastOptions.EmulateBba.Value);
        if (DreamcastOptions.EmulateBba.Value)
            DreamcastNetwork.SerializeBroadbandAdapter(writer);
        DreamcastNetwork.SerializeModem(writer);
        DreamcastBoard.Instance.Sh4.SerializeTimerAndMmu(writer);
        GdRom.Media.Serialize(writer);
        DreamcastEmulator.Instance.BoardSerialIds.Serialize(writer);
        bool console = DreamcastBoard.Instance.Sh4.Platform.IsConsole;
        if (console)
            DreamcastConsoleState.SerializeSystemPeripherals(writer);
        else
            DreamcastHost.RequireArcadeDevices().SerializeSystemPeripherals(writer);
        writer.Write(DreamcastOptions.Broadcast.Value);
        writer.Write(DreamcastOptions.Cable.Value);
        writer.Write(DreamcastOptions.Region.Value);
        if (!console)
            DreamcastHost.RequireArcadeDevices().SerializeCartridge(writer);
        DreamcastReios.Serialize(writer);
        writer.Write(0u);
        if (!serializer.Rollback)
        {
            writer.Write(PendingAudioTag);
            DreamcastAudioOutput.WritePendingSamples(writer);
        }
        Debug.WriteLine($"Saved {(uint)serializer.Size} bytes");
    }

    internal static partial void Deserialize(DreamcastStateDeserializer deserializer)
    {
        BinaryReader reader = deserializer.Reader;
        int version = (int)deserializer.Version;
        Debug.WriteLine($"Loading state version {version}");

        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.DeserializeStatePrefix(reader, version, deserializer.Rollback);
        DreamcastMapleVmu.DeserializeTone(reader, version);
        GdRom.Media.DeserializeAudioSamples(reader);
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.DeserializeStateSuffix(reader, version);
        DreamcastEmulator.Instance.Holly.Deserialize(reader, version);
        DreamcastFirmwareStorage.Deserialize(reader);
        GdRomFirmware.Deserialize(reader, version);
        MapleMachine.DeserializeDevices(reader, version, deserializer.Rollback, DreamcastEmulator.Instance.Holly.RestoreMapleDma);
        DreamcastEmulator.Instance.Holly.GraphicsDeserialize(reader, version, deserializer.Rollback);
        DreamcastBoard.Instance.Sh4.DeserializeRegisters(reader, version, deserializer.Rollback);
        DreamcastOptions.EmulateBba.Value = reader.ReadBoolean();
        DreamcastNetwork.ResetBroadbandAdapter(true);
        if (DreamcastOptions.EmulateBba.Value)
            DreamcastNetwork.DeserializeBroadbandAdapter(reader, version);
        DreamcastNetwork.DeserializeModem(reader);
        DreamcastBoard.Instance.Sh4.DeserializeTimerAndMmu(reader, version);
        GdRom.Media.Deserialize(reader, version >= (int)DreamcastStateVersion.V46);
        deserializer.Skip(16 * sizeof(uint) + 2 * 69, DreamcastStateVersion.V40);
        if (version >= (int)DreamcastStateVersion.V40)
            DreamcastEmulator.Instance.BoardSerialIds.Deserialize(reader);
        deserializer.Skip(5 * sizeof(uint), DreamcastStateVersion.V36);
        bool console = DreamcastBoard.Instance.Sh4.Platform.IsConsole;
        if (console)
            DreamcastConsoleState.DeserializeSystemPeripherals(deserializer);
        else
            DreamcastHost.RequireArcadeDevices().DeserializeSystemPeripherals(reader, version);

        int broadcast = reader.ReadInt32();
        int cable = reader.ReadInt32();
        int region = reader.ReadInt32();
        if (broadcast is < 0 or > 4 || cable is < 0 or > 3 || region is < 0 or > 3)
            throw new DreamcastStateException("Invalid broadcast, cable or region");
        DreamcastOptions.Broadcast.Value = broadcast;
        DreamcastOptions.Cable.Value = cable;
        DreamcastOptions.Region.Value = region;

        if (!console)
            DreamcastHost.RequireArcadeDevices().DeserializeCartridge(reader, version);
        DreamcastReios.Deserialize(reader, version);
        if (version >= (int)DreamcastStateVersion.V50)
        {
            uint achievementsSize = reader.ReadUInt32();
            if (achievementsSize > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new EndOfStreamException();
            reader.BaseStream.Seek(achievementsSize, SeekOrigin.Current);
        }
        if (!deserializer.Rollback && version >= (int)DreamcastStateVersion.V50
            && reader.BaseStream.Length - reader.BaseStream.Position >= PendingAudioTag.Length
            && reader.ReadBytes(PendingAudioTag.Length).AsSpan().SequenceEqual(PendingAudioTag))
        {
            DreamcastAudioOutput.ReadPendingSamples(reader);
        }
        DreamcastBoard.Instance.Sh4.RecomputeNextEvent();
        Debug.WriteLine($"Loaded {(uint)deserializer.Size} bytes");
    }
}

internal sealed partial class DreamcastStateDeserializer
{
    internal DreamcastStateDeserializer(ReadOnlyMemory<byte> data, bool rollback = false)
        : this(OpenState(data), rollback, true)
    {
        Version = (DreamcastStateVersion)Reader.ReadInt32();
        if (Version < DreamcastStateVersion.V65)
            throw new DreamcastStateException(UnsupportedVersion);
        if (Version > DreamcastStateVersion.Current)
            throw new DreamcastStateException(VersionTooRecent);

        if (Version >= DreamcastStateVersion.V42 && DreamcastBoard.Instance.Sh4.Platform.IsConsole)
        {
            uint ramSize = Reader.ReadUInt32();
            if (ramSize != DreamcastBoard.Instance.Sh4.Platform.RamSize)
                throw new DreamcastStateException(IncompatibleRamSize);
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
        if (DreamcastBoard.Instance.Sh4.Platform.IsConsole)
            Writer.Write((uint)DreamcastBoard.Instance.Sh4.Platform.RamSize);
    }
}
