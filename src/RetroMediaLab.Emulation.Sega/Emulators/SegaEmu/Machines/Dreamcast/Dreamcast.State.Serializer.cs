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

    internal static partial void Serialize(DreamcastEmulator machine, DreamcastStateWriter serializer)
    {
        machine.SynchronizeAudio();
        BinaryWriter writer = serializer.Writer;
        machine.AicaChip.SerializeStatePrefix(writer, serializer.Rollback);
        machine.Maple.Audio.SerializeLegacyTone(writer);
        machine.GdRom.Media.SerializeAudioSamples(writer);
        machine.AicaChip.SerializeStateSuffix(writer);
        machine.Holly.Serialize(writer);
        machine.FirmwareStorage.Serialize(writer);
        machine.DriveFirmware.Serialize(writer);
        machine.Maple.SerializeDevices(writer, machine.Holly.CaptureMapleDma);
        machine.Holly.GraphicsSerialize(writer, serializer.Rollback, serializer.DryRun);
        machine.Sh4.SerializeRegisters(writer, serializer.Rollback);
        writer.Write(machine.Options.EmulateBba.Value);
        if (machine.Options.EmulateBba.Value)
            machine.Network.SerializeBroadbandAdapter(writer);
        machine.Network.SerializeModem(writer);
        machine.Sh4.SerializeTimerAndMmu(writer);
        machine.GdRom.Media.Serialize(writer);
        machine.BoardSerialIds.Serialize(writer);
        bool console = machine.Sh4.Platform.IsConsole;
        if (console)
            machine.ConsoleState.SerializeSystemPeripherals(writer);
        else
            machine.Host.RequireArcadeDevices().SerializeSystemPeripherals(writer);
        writer.Write(machine.Options.Broadcast.Value);
        writer.Write(machine.Options.Cable.Value);
        writer.Write(machine.Options.Region.Value);
        if (!console)
            machine.Host.RequireArcadeDevices().SerializeCartridge(writer);
        machine.Reios.Serialize(writer);
        writer.Write(0u);
        if (!serializer.Rollback)
        {
            writer.Write(PendingAudioTag);
            machine.AudioOutput.WritePendingSamples(writer);
        }
        Debug.WriteLine($"Saved {(uint)serializer.Size} bytes");
    }

    internal static partial void Deserialize(DreamcastEmulator machine, DreamcastStateDeserializer deserializer)
    {
        BinaryReader reader = deserializer.Reader;
        int version = (int)deserializer.Version;
        Debug.WriteLine($"Loading state version {version}");

        machine.AicaChip.DeserializeStatePrefix(reader, version, deserializer.Rollback);
        machine.Maple.Audio.DeserializeLegacyTone(reader, version);
        machine.GdRom.Media.DeserializeAudioSamples(reader);
        machine.AicaChip.DeserializeStateSuffix(reader, version);
        machine.Holly.Deserialize(reader, version);
        machine.FirmwareStorage.Deserialize(reader);
        machine.DriveFirmware.Deserialize(reader, version);
        machine.Maple.DeserializeDevices(reader, version, deserializer.Rollback, machine.Holly.RestoreMapleDma);
        machine.Holly.GraphicsDeserialize(reader, version, deserializer.Rollback);
        machine.Sh4.DeserializeRegisters(reader, version, deserializer.Rollback);
        machine.Options.EmulateBba.Value = reader.ReadBoolean();
        machine.Network.ResetBroadbandAdapter(true);
        if (machine.Options.EmulateBba.Value)
            machine.Network.DeserializeBroadbandAdapter(reader, version);
        machine.Network.DeserializeModem(reader);
        machine.Sh4.DeserializeTimerAndMmu(reader, version);
        machine.GdRom.Media.Deserialize(reader, version >= (int)DreamcastStateVersion.V46);
        deserializer.Skip(16 * sizeof(uint) + 2 * 69, DreamcastStateVersion.V40);
        if (version >= (int)DreamcastStateVersion.V40)
            machine.BoardSerialIds.Deserialize(reader);
        deserializer.Skip(5 * sizeof(uint), DreamcastStateVersion.V36);
        bool console = machine.Sh4.Platform.IsConsole;
        if (console)
            machine.ConsoleState.DeserializeSystemPeripherals(deserializer);
        else
            machine.Host.RequireArcadeDevices().DeserializeSystemPeripherals(reader, version);

        int broadcast = reader.ReadInt32();
        int cable = reader.ReadInt32();
        int region = reader.ReadInt32();
        if (broadcast is < 0 or > 4 || cable is < 0 or > 3 || region is < 0 or > 3)
            throw new DreamcastStateException("Invalid broadcast, cable or region");
        machine.Options.Broadcast.Value = broadcast;
        machine.Options.Cable.Value = cable;
        machine.Options.Region.Value = region;

        if (!console)
            machine.Host.RequireArcadeDevices().DeserializeCartridge(reader, version);
        machine.Reios.Deserialize(reader, version);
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
            machine.AudioOutput.ReadPendingSamples(reader);
        }
        machine.Sh4.RecomputeNextEvent();
        machine.RebaseAudioClock();
        Debug.WriteLine($"Loaded {(uint)deserializer.Size} bytes");
    }
}

internal sealed partial class DreamcastStateDeserializer
{
    internal DreamcastStateDeserializer(DreamcastEmulator machine, ReadOnlyMemory<byte> data, bool rollback = false)
        : this(OpenState(data), rollback, true)
    {
        Version = (DreamcastStateVersion)Reader.ReadInt32();
        if (Version < DreamcastStateVersion.V65)
            throw new DreamcastStateException(UnsupportedVersion);
        if (Version > DreamcastStateVersion.Current)
            throw new DreamcastStateException(VersionTooRecent);

        if (Version >= DreamcastStateVersion.V42 && machine.Sh4.Platform.IsConsole)
        {
            uint ramSize = Reader.ReadUInt32();
            if (ramSize != machine.Sh4.Platform.RamSize)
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
    internal DreamcastStateWriter(DreamcastEmulator machine) : this(machine, null, long.MaxValue, false)
    {
    }

    internal DreamcastStateWriter(DreamcastEmulator machine, Memory<byte>? data, long limit, bool rollback)
        : this(data, limit, rollback, true)
    {
        Writer.Write((int)DreamcastStateVersion.Current);
        if (machine.Sh4.Platform.IsConsole)
            Writer.Write((uint)machine.Sh4.Platform.RamSize);
    }
}
