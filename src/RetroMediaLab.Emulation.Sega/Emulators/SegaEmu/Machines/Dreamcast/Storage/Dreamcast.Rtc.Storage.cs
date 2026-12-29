using System.IO;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

/// <summary>Persistance de l'horloge alimentée par la pile, propre à la configuration.</summary>
internal sealed partial class DreamcastHostStorage
{
    private bool _rtcInitialized;
    internal uint ReadRtc() => (_owner.AicaChip.ReadRtcRegister<uint>(0) << 16) | _owner.AicaChip.ReadRtcRegister<uint>(4);
    internal void WriteRtc(uint seconds)
    {
        _owner.AicaChip.WriteRtcRegister(8u, 1u);
        _owner.AicaChip.WriteRtcRegister(4u, seconds & ushort.MaxValue);
        _owner.AicaChip.WriteRtcRegister(0u, seconds >> 16);
    }
    internal void LoadRtc()
    {
        if (_saveDirectory.Length == 0) return;
        var path = Path.Combine(_saveDirectory, DreamcastStorageConstants.RtcFileName);
        if (File.Exists(path))
        {
            using var stream = File.OpenRead(path); using var reader = new BinaryReader(stream);
            if (stream.Length != DreamcastStorageConstants.RtcFileSize || reader.ReadInt32() != DreamcastStorageConstants.RtcFileVersion) throw new InvalidDataException();
            var seconds = reader.ReadUInt32(); var utcTicks = reader.ReadInt64();
            if (utcTicks < DateTime.MinValue.Ticks || utcTicks > DateTime.MaxValue.Ticks) throw new InvalidDataException();
            var elapsed = Math.Max(0, DateTimeOffset.UtcNow.UtcTicks - utcTicks) / TimeSpan.TicksPerSecond;
            WriteRtc(unchecked(seconds + (uint)elapsed));
        }
        _rtcInitialized = true;
    }
    internal void SaveRtc()
    {
        if (!_rtcInitialized || _saveDirectory.Length == 0) return;
        Directory.CreateDirectory(_saveDirectory);
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write(DreamcastStorageConstants.RtcFileVersion); writer.Write(ReadRtc()); writer.Write(DateTimeOffset.UtcNow.UtcTicks);
        File.WriteAllBytes(Path.Combine(_saveDirectory, DreamcastStorageConstants.RtcFileName), stream.ToArray());
    }
}
