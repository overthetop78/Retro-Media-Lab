using System.IO;
using System.Text;
using RetroMediaLab.Emulation.Interfaces;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive
{
    private const uint ContextSignature = 0x53464401;
    private const int FixedContextBytes = 106;

    internal int ContextSize
    {
        get
        {
            int size = checked(FixedContextBytes + Encoding.UTF8.GetByteCount(_imagePath ?? "") +
                Controller.ContextSize + _writtenPulses.Count * 4);
            if (_image is not null)
                for (int cylinder = 0; cylinder < Cylinders; cylinder++) size = checked(size + 4 + ContextFlux(cylinder).Length * 4);
            return size;
        }
    }

    private uint[] ContextFlux(int cylinder) => _contextFlux[cylinder] ??=
        _image!.ReadTrack(cylinder, 0, MfmEncoding, MfmCellNanoseconds, RevolutionNanoseconds,
            s_encoding).Revolutions[0].FluxIntervalsNanoseconds.ToArray();

    internal byte[] SaveContext()
    {
        int size = ContextSize;
        using var stream = new MemoryStream(size);
        using var writer = new BinaryWriter(stream);
        writer.Write(ContextSignature); writer.Write(size);
        byte[] path = Encoding.UTF8.GetBytes(_imagePath ?? "");
        writer.Write(path.Length); writer.Write(path);
        writer.Write(_image is not null); writer.Write(IsReadOnly);
        writer.Write(_writingImage is not null);
        writer.Write(_timeTicks);
        writer.Write(_serialHalfClocks);
        writer.Write(_eventBaseHalfClocks);
        writer.Write(_eventBaseTimeTicks);
        writer.Write(_writeStarted);
        writer.Write(_lastMasterTick);
        writer.Write(_clockRemainder);
        writer.Write(_resetAsserted);
        writer.Write(_motor);
        writer.Write(_window);
        writer.Write(_cylinder);
        writer.Write(_cell);
        writer.Write(_cellRemainder);
        writer.Write(_writingCylinder);
        writer.Write(_writePhase);
        writer.Write(_writtenPulses.Count);
        foreach (uint pulse in _writtenPulses) writer.Write(pulse);
        byte[] controller = Controller.SaveContext();
        writer.Write(controller.Length); writer.Write(controller);
        writer.Write(_image is null ? 0 : Cylinders);
        if (_image is not null)
            for (int cylinder = 0; cylinder < Cylinders; cylinder++)
            {
                uint[] flux = ContextFlux(cylinder);
                writer.Write(flux.Length);
                foreach (uint interval in flux) writer.Write(interval);
            }
        writer.Flush();
        if (stream.Length != size) throw new InvalidOperationException("SF-7000 context size mismatch.");
        return stream.ToArray();
    }

    private sealed class ContextState
    {
        internal string Path = "";
        internal bool HasImage, ReadOnly, Writing;
        internal byte[] Controller = [];
        internal uint[] Pulses = [];
        internal uint[][] Tracks = [];
        internal ulong _timeTicks;
        internal ulong _serialHalfClocks;
        internal ulong _eventBaseHalfClocks;
        internal ulong _eventBaseTimeTicks;
        internal ulong _writeStarted;
        internal ulong _lastMasterTick;
        internal ulong _clockRemainder;
        internal bool _resetAsserted;
        internal bool _motor;
        internal bool _window;
        internal int _cylinder;
        internal int _cell;
        internal int _cellRemainder;
        internal int _writingCylinder;
        internal uint _writePhase;
    }

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (InvalidDataException) { return false; }
        catch (IOException) { return false; }
        catch (ArgumentException) { return false; }
        catch (OverflowException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadUInt32() != ContextSignature || reader.ReadInt32() != context.Length)
            throw new InvalidDataException("Invalid SF-7000 disk context header.");
        var state = new ContextState();
        int pathLength = ReadCount(reader, 1);
        state.Path = Encoding.UTF8.GetString(reader.ReadBytes(pathLength));
        state.HasImage = reader.ReadBoolean(); state.ReadOnly = reader.ReadBoolean(); state.Writing = reader.ReadBoolean();
        state._timeTicks = reader.ReadUInt64();
        state._serialHalfClocks = reader.ReadUInt64();
        state._eventBaseHalfClocks = reader.ReadUInt64();
        state._eventBaseTimeTicks = reader.ReadUInt64();
        state._writeStarted = reader.ReadUInt64();
        state._lastMasterTick = reader.ReadUInt64();
        state._clockRemainder = reader.ReadUInt64();
        state._resetAsserted = reader.ReadBoolean();
        state._motor = reader.ReadBoolean();
        state._window = reader.ReadBoolean();
        state._cylinder = reader.ReadInt32();
        state._cell = reader.ReadInt32();
        state._cellRemainder = reader.ReadInt32();
        state._writingCylinder = reader.ReadInt32();
        state._writePhase = reader.ReadUInt32();
        int count = ReadCount(reader, 4);
        state.Pulses = new uint[count];
        for (int i = 0; i < count; i++) state.Pulses[i] = reader.ReadUInt32();
        count = ReadCount(reader, 1); state.Controller = reader.ReadBytes(count);
        count = reader.ReadInt32();
        if (count != (state.HasImage ? Cylinders : 0)) throw new InvalidDataException("Invalid SF-7000 track count.");
        state.Tracks = new uint[count][];
        for (int cylinder = 0; cylinder < count; cylinder++)
        {
            int pulses = ReadCount(reader, 4);
            var flux = state.Tracks[cylinder] = new uint[pulses];
            ulong sum = 0;
            for (int i = 0; i < pulses; i++)
            {
                uint interval = reader.ReadUInt32();
                sum += interval;
                if (interval == 0 || sum > RevolutionNanoseconds) throw new InvalidDataException("Invalid SF-7000 flux interval.");
                flux[i] = interval;
            }
        }
        if (stream.Position != stream.Length || state.HasImage != (_image is not null) ||
            state.Path != (_imagePath ?? "") || state.ReadOnly != IsReadOnly ||
            !Controller.CanLoadContext(state.Controller) ||
            (uint)state._cylinder >= Cylinders || (uint)state._writingCylinder >= Cylinders ||
            (uint)state._cell >= RevolutionCells || (uint)state._cellRemainder >= CellTicks ||
            state._writePhase >= RevolutionNanoseconds || state._clockRemainder > uint.MaxValue ||
            state._eventBaseHalfClocks > state._serialHalfClocks || state._eventBaseTimeTicks > state._timeTicks ||
            state._timeTicks > ulong.MaxValue / NanosecondsPerControllerTick ||
            state.Writing && (!state.HasImage || state.ReadOnly || !state._motor ||
                state._writeStarted > state._timeTicks * NanosecondsPerControllerTick) ||
            !state.Writing && state.Pulses.Length != 0)
            throw new InvalidDataException("Invalid SF-7000 disk context.");
        uint previous = 0;
        foreach (uint pulse in state.Pulses)
        {
            if (pulse < previous || pulse > state._timeTicks * NanosecondsPerControllerTick - state._writeStarted)
                throw new InvalidDataException("Invalid SF-7000 pending transition.");
            previous = pulse;
        }
        if (state.ReadOnly && state.HasImage)
            for (int cylinder = 0; cylinder < Cylinders; cylinder++)
                if (!ContextFlux(cylinder).AsSpan().SequenceEqual(state.Tracks[cylinder]))
                    throw new InvalidDataException("The read-only SF-7000 medium no longer matches the state.");
        return state;
    }

    private static int ReadCount(BinaryReader reader, int itemSize)
    {
        int count = reader.ReadInt32();
        if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / itemSize)
            throw new InvalidDataException("Invalid SF-7000 context count.");
        return count;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        ContextState state = ParseContext(context);
        _writtenPulses.EnsureCapacity(state.Pulses.Length);
        if (state.HasImage && !state.ReadOnly)
            for (int cylinder = 0; cylinder < Cylinders; cylinder++)
            {
                uint[] flux = state.Tracks[cylinder];
                if (ContextFlux(cylinder).AsSpan().SequenceEqual(flux)) continue;
                var pulses = new uint[flux.Length]; uint position = 0;
                for (int i = 0; i < flux.Length; i++) pulses[i] = position = checked(position + flux[i]);
                _image!.WriteTrackWindow(cylinder, 0, MfmEncoding, MfmCellNanoseconds, RevolutionNanoseconds,
                    0, RevolutionNanoseconds, pulses, s_encoding, includeEndingInstant: true);
            }
        Controller.LoadContext(state.Controller);
        _timeTicks = state._timeTicks;
        _serialHalfClocks = state._serialHalfClocks;
        _eventBaseHalfClocks = state._eventBaseHalfClocks;
        _eventBaseTimeTicks = state._eventBaseTimeTicks;
        _writeStarted = state._writeStarted;
        _lastMasterTick = state._lastMasterTick;
        _clockRemainder = state._clockRemainder;
        _resetAsserted = state._resetAsserted;
        _motor = state._motor;
        _window = state._window;
        _cylinder = state._cylinder;
        _cell = state._cell;
        _cellRemainder = state._cellRemainder;
        _writingCylinder = state._writingCylinder;
        _writePhase = state._writePhase;
        _writingImage = state.Writing ? _image : null;
        _writtenPulses.Clear(); _writtenPulses.AddRange(state.Pulses);
        Array.Clear(_tracks); Array.Clear(_contextFlux);
        for (int cylinder = 0; cylinder < state.Tracks.Length; cylinder++) _contextFlux[cylinder] = state.Tracks[cylinder];
    }
}
