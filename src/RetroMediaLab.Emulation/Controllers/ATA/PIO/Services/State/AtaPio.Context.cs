using System.IO;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public byte[] SaveContext()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(0x41544101u); writer.Write(_clock);
        writer.Write((int)_phase);
        writer.Write((byte)_command);
        writer.Write(_control);
        writer.Write(_unit);
        writer.Write(_remaining);
        writer.Write(_offset);
        writer.Write(_length);
        writer.Write(_committed);
        writer.Write(_delay);
        writer.Write(_transferError);
        writer.Write(_dataOnly);
        writer.Write(_firstWrite);
        writer.Write(_irq);
        writer.Write(_addressWrapped);
        for (int unit = 0; unit < _drives.Length; unit++)
        {
            var drive = _drives[unit]; var image = _disk(unit);
            if (drive.Image is not null && !ReferenceEquals(drive.Image, image))
                throw new InvalidOperationException("Observe the media change before capturing ATA state.");
            WriteContextMedia(writer, image);
            writer.Write(drive.Image is not null); writer.Write(drive.Signals is not null);
            writer.Write(drive.Buffer);
            writer.Write(drive.Error);
            writer.Write(drive.Features);
            writer.Write(drive.Count);
            writer.Write(drive.Sector);
            writer.Write(drive.CylinderLow);
            writer.Write(drive.CylinderHigh);
            writer.Write(drive.Head);
            writer.Write(drive.Status);
            writer.Write(drive.Heads);
            writer.Write(drive.Sectors);
            writer.Write(drive.Multiple);
            writer.Write(drive.Track);
            writer.Write(drive.EightBit);
            writer.Write(drive.PreserveSettings);
            writer.Write(drive.Interrupt);
            writer.Write(drive.ReadLatency);
            writer.Write(drive.WriteLatency);
            writer.Write(drive.Speed);
            writer.Write(drive.Reads);
            writer.Write(drive.Writes);
            writer.Write(drive.Seeks);
        }
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid ATA PIO context.", nameof(state));
        _phase = parsed._phase;
        _command = parsed._command;
        _control = parsed._control;
        _unit = parsed._unit;
        _remaining = parsed._remaining;
        _offset = parsed._offset;
        _length = parsed._length;
        _committed = parsed._committed;
        _delay = parsed._delay;
        _transferError = parsed._transferError;
        _dataOnly = parsed._dataOnly;
        _firstWrite = parsed._firstWrite;
        _irq = parsed._irq;
        _addressWrapped = parsed._addressWrapped;
        for (int unit = 0; unit < _drives.Length; unit++) _drives[unit] = parsed._drives[unit];
    }

    private AtaPio? ParseContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < 8 || state.Length > C.DriveCount * (C.SectorBytes * C.MaximumMultiple + 256) + 128) return null;
        try
        {
            using var stream = new MemoryStream(state.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x41544101u || reader.ReadInt32() != _clock) return null;
            // No media/signals in the temporary instance: its constructor cannot notify the board.
            var parsed = new AtaPio(_ => null, _clock);
            parsed._phase = (AtaPhase)reader.ReadInt32();
            parsed._command = (AtaCommand)reader.ReadByte();
            parsed._control = reader.ReadByte();
            parsed._unit = reader.ReadInt32();
            parsed._remaining = reader.ReadInt32();
            parsed._offset = reader.ReadInt32();
            parsed._length = reader.ReadInt32();
            parsed._committed = reader.ReadInt32();
            parsed._delay = reader.ReadInt64();
            parsed._transferError = reader.ReadByte();
            parsed._dataOnly = ReadContextFlag(reader);
            parsed._firstWrite = ReadContextFlag(reader);
            parsed._irq = ReadContextFlag(reader);
            parsed._addressWrapped = ReadContextFlag(reader);
            if ((uint)parsed._phase > (uint)AtaPhase.Committing || (uint)parsed._unit >= C.DriveCount
                || parsed._remaining < 0 || parsed._remaining > C.MaximumSectorCount
                || parsed._length < 0 || parsed._length > C.SectorBytes * C.MaximumMultiple || parsed._length % C.SectorBytes != 0
                || parsed._offset < 0 || parsed._offset > parsed._length
                || parsed._committed < 0 || parsed._committed > parsed._length || parsed._committed % C.SectorBytes != 0
                || parsed._delay < 0) return null;
            for (int unit = 0; unit < _drives.Length; unit++)
            {
                var image = _disk(unit);
                if (!ReadContextMedia(reader, image)) return null;
                bool observed = ReadContextFlag(reader), signals = ReadContextFlag(reader);
                if (observed && image is null || signals && !observed) return null;
                var drive = parsed._drives[unit];
                drive.Image = observed ? image : null;
                drive.Signals = signals ? _driveSignals?.Invoke(unit) : null;
                if (signals && drive.Signals is null) return null;
                stream.ReadExactly(drive.Buffer);
                drive.Error = reader.ReadByte();
                drive.Features = reader.ReadByte();
                drive.Count = reader.ReadByte();
                drive.Sector = reader.ReadByte();
                drive.CylinderLow = reader.ReadByte();
                drive.CylinderHigh = reader.ReadByte();
                drive.Head = reader.ReadByte();
                drive.Status = reader.ReadByte();
                drive.Heads = reader.ReadInt32();
                drive.Sectors = reader.ReadInt32();
                drive.Multiple = reader.ReadInt32();
                drive.Track = reader.ReadInt32();
                drive.EightBit = ReadContextFlag(reader);
                drive.PreserveSettings = ReadContextFlag(reader);
                drive.Interrupt = ReadContextFlag(reader);
                drive.ReadLatency = reader.ReadInt32();
                drive.WriteLatency = reader.ReadInt32();
                drive.Speed = reader.ReadInt32();
                drive.Reads = reader.ReadInt64();
                drive.Writes = reader.ReadInt64();
                drive.Seeks = reader.ReadInt64();
                if (drive.Heads < 0 || drive.Heads > C.MaximumHeads || drive.Sectors < 0 || drive.Sectors > C.MaximumSectorsPerTrack
                    || drive.Multiple < 0 || drive.Multiple > C.MaximumMultiple || (drive.Multiple & (drive.Multiple - 1)) != 0
                    || drive.Track < 0 || drive.ReadLatency < 0 || drive.ReadLatency > C.MaximumLatencyMilliseconds
                    || drive.WriteLatency < 0 || drive.WriteLatency > C.MaximumLatencyMilliseconds || drive.Speed < 0
                    || drive.Reads < 0 || drive.Writes < 0 || drive.Seeks < 0) return null;
            }
            if (stream.Position != stream.Length || !parsed.Current.EightBit && (parsed._offset & 1) != 0) return null;
            if (parsed._phase is AtaPhase.Sending or AtaPhase.Receiving
                && (parsed._offset >= parsed._length || parsed.Current.Image is null || !parsed.Drq)) return null;
            bool irq = (parsed._control & (C.DisableInterrupt | C.SoftwareReset)) == 0
                && _disk(parsed._unit) is not null && parsed.Current.Interrupt;
            return parsed._irq == irq ? parsed : null;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
    }

    private static void WriteContextMedia(BinaryWriter writer, IDiskSectors? image)
    {
        writer.Write(image is not null);
        if (image is null) return;
        writer.Write(image.SectorSize); writer.Write(image.SectorCount); writer.Write(image.Cylinders);
        writer.Write(image.Heads); writer.Write(image.SectorsPerTrack); writer.Write(image.IsReadOnly);
    }

    private static bool ReadContextMedia(BinaryReader reader, IDiskSectors? image)
    {
        bool present = ReadContextFlag(reader);
        if (present != (image is not null)) return false;
        if (!present) return true;
        return reader.ReadInt32() == image!.SectorSize && reader.ReadInt64() == image.SectorCount
            && reader.ReadInt64() == image.Cylinders && reader.ReadInt32() == image.Heads
            && reader.ReadInt32() == image.SectorsPerTrack && ReadContextFlag(reader) == image.IsReadOnly;
    }

    private static bool ReadContextFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid ATA PIO flag.");
        return value != 0;
    }
}
