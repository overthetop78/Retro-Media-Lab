using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastStateSerializer
{
    internal static void Serialize(DreamcastEmulator machine, DreamcastStateWriter serializer)
    {
        if (!machine.Sh4.Platform.IsConsole)
            throw new NotSupportedException(ErrorMessages.ContentRefused());
        machine.SynchronizeAudio();
        BinaryWriter writer = serializer.Writer;
        // Une sauvegarde de partie ne remplace pas la pile de l’horloge.
        machine.AicaChip.SerializeStatePrefix(writer, serializer.Rollback, includeRtc: serializer.Rollback);
        machine.GdRom.Media.SerializeAudioSamples(writer);
        machine.AicaChip.SerializeStateSuffix(writer);
        machine.Holly.Serialize(writer);
        machine.NvMemory.Serialize(writer);
        machine.GdRom.Serialize(writer);
        machine.Maple.SerializeDevices(writer, machine.Holly.CaptureMapleDma);
        machine.Holly.GraphicsSerialize(writer, serializer.Rollback, serializer.DryRun);
        machine.Sh4.SerializeRegisters(writer, serializer.Rollback);
        writer.Write(machine.Options.EmulateBba.Value);
        if (machine.Options.EmulateBba.Value)
            machine.Network.SerializeBroadbandAdapter(writer);
        machine.Network.SerializeModem(writer);
        machine.Sh4.SerializeTimerAndMmu(writer);
        machine.GdRom.Media.Serialize(writer);
        writer.Write(machine.Options.Broadcast.Value);
        writer.Write(machine.Options.Cable.Value);
        writer.Write(machine.Options.Region.Value);
        machine.GdRomHle.Serialize(writer);
        machine.Reios.Serialize(writer);
        if (!serializer.Rollback)
            machine.AudioOutput.WritePendingSamples(writer);
        Debug.WriteLine(DreamcastStateDiagnostics.SavedBytes(serializer.Size));
    }

    internal static void Deserialize(DreamcastEmulator machine, DreamcastStateDeserializer deserializer)
    {
        if (!machine.Sh4.Platform.IsConsole)
            throw new NotSupportedException(ErrorMessages.ContentRefused());
        BinaryReader reader = deserializer.Reader;

        // Consomme aussi les anciens contextes, mais conserve l’heure courante hors rollback.
        machine.AicaChip.DeserializeStatePrefix(reader, deserializer.Rollback, restoreRtc: deserializer.Rollback);
        machine.GdRom.Media.DeserializeAudioSamples(reader);
        machine.AicaChip.DeserializeStateSuffix(reader);
        machine.Holly.Deserialize(reader);
        machine.NvMemory.Deserialize(reader);
        machine.GdRom.Deserialize(reader);
        machine.Maple.DeserializeDevices(reader, deserializer.Rollback, machine.Holly.RestoreMapleDma);
        machine.Holly.GraphicsDeserialize(reader, deserializer.Rollback);
        machine.Sh4.DeserializeRegisters(reader, deserializer.Rollback);
        machine.Options.EmulateBba.Value = reader.ReadBoolean();
        machine.Network.ResetBroadbandAdapter(true);
        if (machine.Options.EmulateBba.Value)
            machine.Network.DeserializeBroadbandAdapter(reader);
        machine.Network.DeserializeModem(reader);
        machine.Sh4.DeserializeTimerAndMmu(reader);
        machine.GdRom.Media.Deserialize(reader);

        int broadcast = reader.ReadInt32();
        int cable = reader.ReadInt32();
        int region = reader.ReadInt32();
        if (broadcast is < 0 or > 4 || cable is < 0 or > 3 || region is < 0 or > 3)
            throw new DreamcastStateException(DreamcastStateDiagnostics.InvalidVideoConfiguration);
        machine.Options.Broadcast.Value = broadcast;
        machine.Options.Cable.Value = cable;
        machine.Options.Region.Value = region;

        machine.GdRomHle.Deserialize(reader);
        machine.Reios.Deserialize(reader);
        if (!deserializer.Rollback)
            machine.AudioOutput.ReadPendingSamples(reader);
        machine.Sh4.RecomputeNextEvent();
        machine.RebaseAudioClock();
        Debug.WriteLine(DreamcastStateDiagnostics.LoadedBytes(deserializer.Size));
    }
}
