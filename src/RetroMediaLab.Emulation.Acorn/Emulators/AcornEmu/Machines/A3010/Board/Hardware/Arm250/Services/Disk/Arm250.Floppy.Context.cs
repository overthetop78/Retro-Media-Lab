using System.IO;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;
using RetroMediaLab.Emulation.Interfaces;
using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Hardware.Arm250.Constants.Arm250BoardConstants;
using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250FloppyDrive
{
    private const uint ContextSignature = 0xa2fd0001;

    private sealed class TrackState
    {
        internal string Encoding = "";
        internal uint Cell;
        internal uint[] Flux = [];
    }

    private sealed class MediaState
    {
        internal IEmulationDiskImage Image = null!;
        internal int Cylinders, Heads;
        internal TrackState[] Tracks = [];
    }

    private sealed class ContextState
    {
        internal byte[] Controller = [];
        internal int Speed;
        internal int[] Cylinders = new int[4], Rotation = new int[4];
        internal bool[] Changed = new bool[4];
        internal long[] Seeks = new long[4];
        internal bool Window, Index, Writing, Mfm;
        internal ulong CoreBase, CrystalBase, StartNs, WriteStarted;
        internal uint RotationNs, WritePhase, Cell;
        internal int Divider, Unit, Cylinder, Head;
        internal uint[] Pulses = [];
        internal MediaState?[] Media = new MediaState?[4];
    }

    internal byte[] SaveContext()
    {
        MaterializeEventTimes();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(ContextSignature);
        writer.Write(0);
        byte[] controller = _superIo.SaveContext();
        writer.Write(controller.Length); writer.Write(controller);
        writer.Write(MechanicalSpeedPercent);
        for (int unit = 0; unit < 4; unit++)
        {
            writer.Write(_cylinders[unit]); writer.Write(_rotation[unit]);
            writer.Write(_changed[unit]); writer.Write(_seeks[unit]);
        }
        writer.Write(_window); writer.Write(_index);
        writer.Write(_eventCoreBase); writer.Write(_eventCrystalBase); writer.Write(_eventStartNs);
        writer.Write(_eventRotationNs); writer.Write(_eventDivider);
        writer.Write(_writingImage is not null);
        writer.Write(_writingUnit); writer.Write(_writingCylinder); writer.Write(_writingHead);
        writer.Write(_writePhase); writer.Write(_writeCellNs); writer.Write(_writingMfm); writer.Write(_writeStarted);
        writer.Write(_pulses.Count);
        foreach (uint pulse in _pulses) writer.Write(pulse);
        for (int unit = 0; unit < 4; unit++)
        {
            var image = _images(unit);
            writer.Write(image is not null);
            if (image is null) continue;
            writer.Write(image.SourcePath ?? ""); writer.Write(image.FormatId); writer.Write(image.IsReadOnly);
            writer.Write(checked((int)image.Cylinders)); writer.Write(image.Heads);
            for (int cylinder = 0; cylinder < image.Cylinders; cylinder++)
                for (int head = 0; head < image.Heads; head++)
                {
                    var track = image.ReadTrack(cylinder, head, Wd1770DriveConstants.MfmEncoding, 1000, Arm250BoardConstants.RevolutionNanoseconds, MfmAttributes);
                    // A raw flux container need not declare an encoding. These parameters are only
                    // used for its write API; sector containers supply their actual descriptor.
                    writer.Write(track.EncodingId ?? Wd1770DriveConstants.MfmEncoding);
                    writer.Write(track.BitCellNanoseconds == 0 ? 1000u : track.BitCellNanoseconds);
                    var revolution = track.Revolutions.Single();
                    if (revolution.IndexTimeNanoseconds != Arm250BoardConstants.RevolutionNanoseconds)
                        throw new NotSupportedException("The ARM250 drive context requires its 300 RPM revolution.");
                    writer.Write(revolution.FluxIntervalsNanoseconds.Count);
                    foreach (uint interval in revolution.FluxIntervalsNanoseconds) writer.Write(interval);
                }
        }
        writer.Flush();
        int length = checked((int)stream.Length);
        stream.Position = 4; writer.Write(length); writer.Flush();
        return stream.ToArray();
    }

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or OverflowException)
        { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadUInt32() != ContextSignature || reader.ReadInt32() != context.Length)
            throw new InvalidDataException("Invalid ARM250 floppy context header.");
        var state = new ContextState();
        state.Controller = reader.ReadBytes(ReadCount(reader, 1));
        if (!_superIo.CanLoadContext(state.Controller)) throw new InvalidDataException("Invalid SuperIO state.");
        var controller = new Upc82C711(_ => 0, (_, _) => { }, driveTypeHigh: true, alternatePrecompensation: false);
        controller.LoadContext(state.Controller);
        state.Speed = reader.ReadInt32();
        if (state.Speed < 0) throw new InvalidDataException("Invalid mechanical speed.");
        for (int unit = 0; unit < 4; unit++)
        {
            state.Cylinders[unit] = reader.ReadInt32(); state.Rotation[unit] = reader.ReadInt32();
            state.Changed[unit] = ReadFlag(reader); state.Seeks[unit] = reader.ReadInt64();
            if ((uint)state.Cylinders[unit] >= Arm250BoardConstants.Cylinders || (uint)state.Rotation[unit] >= Arm250BoardConstants.RevolutionTicks || state.Seeks[unit] < 0)
                throw new InvalidDataException("Invalid drive position.");
        }
        state.Window = ReadFlag(reader); state.Index = ReadFlag(reader);
        state.CoreBase = reader.ReadUInt64(); state.CrystalBase = reader.ReadUInt64(); state.StartNs = reader.ReadUInt64();
        state.RotationNs = reader.ReadUInt32(); state.Divider = reader.ReadInt32();
        state.Writing = ReadFlag(reader);
        state.Unit = reader.ReadInt32(); state.Cylinder = reader.ReadInt32(); state.Head = reader.ReadInt32();
        state.WritePhase = reader.ReadUInt32(); state.Cell = reader.ReadUInt32(); state.Mfm = ReadFlag(reader); state.WriteStarted = reader.ReadUInt64();
        state.Pulses = new uint[ReadCount(reader, 4)];
        uint previous = 0;
        for (int i = 0; i < state.Pulses.Length; i++)
        {
            uint pulse = reader.ReadUInt32();
            if (pulse < previous || pulse > Arm250BoardConstants.RevolutionNanoseconds) throw new InvalidDataException("Invalid pending pulse.");
            state.Pulses[i] = previous = pulse;
        }
        if (state.Divider is not (3 or 5 or 6) || state.RotationNs >= Arm250BoardConstants.RevolutionNanoseconds ||
            (uint)state.Unit >= 4 || (uint)state.Cylinder >= Arm250BoardConstants.Cylinders || (uint)state.Head >= 2 ||
            state.WritePhase >= Arm250BoardConstants.RevolutionNanoseconds || !state.Writing && state.Pulses.Length != 0)
            throw new InvalidDataException("Invalid floppy timing state.");
        ulong now = HalfTicksToNanoseconds(checked(controller.CrystalTicks * 2));
        if (state.CoreBase > controller.FloppyWriteSignalHalfClocks || state.CrystalBase > controller.CrystalTicks ||
            state.StartNs > now || state.Writing && (state.WriteStarted > now || !controller.FloppyWriteEnable ||
                !controller.MotorEnabled(state.Unit)))
            throw new InvalidDataException("Invalid event chronology.");
        if (state.Writing && state.Pulses.Any(pulse => pulse > now - state.WriteStarted + (ulong)controller.WritePrecompensationNanoseconds))
            throw new InvalidDataException("Pending pulse exceeds captured time.");
        for (int unit = 0; unit < 4; unit++)
        {
            bool present = ReadFlag(reader);
            var image = _images(unit);
            if (present != (image is not null)) throw new InvalidDataException("Mounted medium changed.");
            if (!present) continue;
            string path = reader.ReadString(), format = reader.ReadString();
            bool readOnly = ReadFlag(reader);
            int cylinders = reader.ReadInt32(), heads = reader.ReadInt32();
            if (path != (image!.SourcePath ?? "") || format != image.FormatId || readOnly != image.IsReadOnly ||
                cylinders != image.Cylinders || heads != image.Heads || cylinders is < 1 or > Arm250BoardConstants.Cylinders || heads is < 1 or > 2)
                throw new InvalidDataException("Incompatible mounted medium.");
            var media = state.Media[unit] = new MediaState { Image = image, Cylinders = cylinders, Heads = heads, Tracks = new TrackState[cylinders * heads] };
            for (int i = 0; i < media.Tracks.Length; i++)
            {
                var track = media.Tracks[i] = new TrackState { Encoding = reader.ReadString(), Cell = reader.ReadUInt32() };
                if (track.Encoding != Wd1770DriveConstants.MfmEncoding && track.Encoding != Wd1770DriveConstants.FmEncoding || track.Cell is < 500 or > 8000)
                    throw new InvalidDataException("Invalid track descriptor.");
                track.Flux = new uint[ReadCount(reader, 4)];
                ulong sum = 0;
                foreach (ref uint interval in track.Flux.AsSpan())
                {
                    interval = reader.ReadUInt32(); sum += interval;
                    if (interval == 0 || sum > Arm250BoardConstants.RevolutionNanoseconds) throw new InvalidDataException("Invalid physical track.");
                }
                if (readOnly && !CurrentTrack(media, i, track).AsSpan().SequenceEqual(track.Flux))
                    throw new InvalidDataException("Read-only medium changed.");
            }
        }
        if (stream.Position != stream.Length || state.Writing &&
            (state.Media[state.Unit] is not { Image.IsReadOnly: false } writingMedia ||
             state.Cylinder >= writingMedia.Cylinders || state.Head >= writingMedia.Heads || state.Cell == 0))
            throw new InvalidDataException("Invalid floppy context.");
        return state;
    }

    private static uint[] CurrentTrack(MediaState media, int index, TrackState track)
        => media.Image.ReadTrack(index / media.Heads, index % media.Heads, track.Encoding, track.Cell,
            Arm250BoardConstants.RevolutionNanoseconds, track.Encoding == Wd1770DriveConstants.MfmEncoding ? MfmAttributes : FmAttributes)
            .Revolutions.Single().FluxIntervalsNanoseconds.ToArray();

    private static bool ReadFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid flag.");
        return value != 0;
    }

    private static int ReadCount(BinaryReader reader, int size)
    {
        int count = reader.ReadInt32();
        if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / size)
            throw new InvalidDataException("Invalid context count.");
        return count;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var state = ParseContext(context);
        foreach (var media in state.Media)
        {
            if (media is null || media.Image.IsReadOnly) continue;
            for (int i = 0; i < media.Tracks.Length; i++)
            {
                var track = media.Tracks[i];
                if (CurrentTrack(media, i, track).AsSpan().SequenceEqual(track.Flux)) continue;
                uint position = 0;
                var transitions = new uint[track.Flux.Length];
                for (int j = 0; j < transitions.Length; j++) transitions[j] = position = checked(position + track.Flux[j]);
                media.Image.WriteTrackWindow(i / media.Heads, i % media.Heads, track.Encoding, track.Cell,
                    Arm250BoardConstants.RevolutionNanoseconds, 0, Arm250BoardConstants.RevolutionNanoseconds, transitions,
                    track.Encoding == Wd1770DriveConstants.MfmEncoding ? MfmAttributes : FmAttributes, includeEndingInstant: true);
            }
        }
        _superIo.LoadContext(state.Controller);
        MechanicalSpeedPercent = state.Speed;
        state.Cylinders.CopyTo(_cylinders, 0); state.Rotation.CopyTo(_rotation, 0);
        state.Changed.CopyTo(_changed, 0); state.Seeks.CopyTo(_seeks, 0);
        _window = state.Window; _index = state.Index;
        _eventCoreBase = state.CoreBase; _eventCrystalBase = state.CrystalBase; _eventStartNs = state.StartNs;
        _eventRotationNs = state.RotationNs; _eventDivider = state.Divider;
        _eventTimesDirty = false;
        _writingUnit = state.Unit; _writingCylinder = state.Cylinder; _writingHead = state.Head;
        _writePhase = state.WritePhase; _writeCellNs = state.Cell; _writingMfm = state.Mfm; _writeStarted = state.WriteStarted;
        _writingImage = state.Writing ? _images(state.Unit) : null;
        _pulses.Clear(); _pulses.AddRange(state.Pulses);
        _track = null; _trackImage = null;
    }
}
