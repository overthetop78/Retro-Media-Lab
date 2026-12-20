using System.IO;
using A3020BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Constants.A3020BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Services;

internal partial class A3020Board
{
    private const uint NativeContextSignature = 0xa2ac0001;

    public Type? StateType => _arm250Board is null ? null : typeof(byte[]);

    public object CaptureState() => CaptureNativeContext();

    public void RestoreState(object state)
    {
        if (state is not byte[] context) throw new ArgumentException("Invalid ARM250 state type.", nameof(state));
        LoadNativeContext(context);
    }


    private sealed class NativeContext
    {
        internal int LastBusTicks, DmaTicks, RefreshTicks, AudioPhase;
        internal long MasterTicks, CpuPhase;
        internal bool Merge, BusLocked, CpuBusy, Break;
        internal double LastFrameSeconds, SpeakerLeft, SpeakerRight;
        internal byte LatchA, LatchB;
        internal int[] FloppySpeed = [];
        internal short[] Audio = [];
        internal byte[] Chip = [], Board = [], Keyboard = [], Cmos = [];
    }

    internal byte[] CaptureNativeContext()
    {
        if (_integrated is null || _arm250Board is null) throw new NotSupportedException();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(NativeContextSignature); writer.Write(0);
        writer.Write(_cpuClockHz); writer.Write(_memoryMasterTicks);
        writer.Write(_lastBusMasterTicks); writer.Write(_mergeInternalCyclePending);
        writer.Write(_masterTicks); writer.Write(_cpuPhase); writer.Write(_dmaTicks); writer.Write(_refreshTicks);
        writer.Write(_busLocked); writer.Write(_cpuBusBusy); writer.Write(_break); writer.Write(_lastFrameSeconds);
        writer.Write(_floppyLatchA); writer.Write(_floppyLatchB);
        writer.Write(_floppySpeed.Length); foreach (int speed in _floppySpeed) writer.Write(speed);
        writer.Write(_audioPhase); writer.Write(_speakerLeft); writer.Write(_speakerRight);
        writer.Write(_audio.Count); foreach (short sample in _audio) writer.Write(sample);
        foreach (byte[] part in new[] { _integrated.SaveContext(), _arm250Board.SaveContext(), _keyboard.SaveContext(), _cmos.SaveContext() })
        { writer.Write(part.Length); writer.Write(part); }
        writer.Flush();
        int length = checked((int)stream.Length);
        stream.Position = 4; writer.Write(length); writer.Flush();
        return stream.ToArray();
    }

    internal bool CanLoadNativeContext(ReadOnlySpan<byte> context)
    {
        try { ParseNativeContext(context); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or OverflowException)
        { return false; }
    }

    private NativeContext ParseNativeContext(ReadOnlySpan<byte> context)
    {
        if (_integrated is null || _arm250Board is null) throw new InvalidDataException("Not an ARM250 machine.");
        using var stream = new MemoryStream(context.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadUInt32() != NativeContextSignature || reader.ReadInt32() != context.Length ||
            reader.ReadInt32() != _cpuClockHz || reader.ReadInt32() != _memoryMasterTicks)
            throw new InvalidDataException("Incompatible ARM250 machine context.");
        var state = new NativeContext
        {
            LastBusTicks = reader.ReadInt32(), Merge = ReadNativeFlag(reader),
            MasterTicks = reader.ReadInt64(), CpuPhase = reader.ReadInt64(),
            DmaTicks = reader.ReadInt32(), RefreshTicks = reader.ReadInt32(),
            BusLocked = ReadNativeFlag(reader), CpuBusy = ReadNativeFlag(reader), Break = ReadNativeFlag(reader),
            LastFrameSeconds = reader.ReadDouble(), LatchA = reader.ReadByte(), LatchB = reader.ReadByte()
        };
        int speeds = ReadNativeCount(reader, 4);
        if (speeds != _floppySpeed.Length) throw new InvalidDataException("Invalid drive settings.");
        state.FloppySpeed = new int[speeds];
        for (int i = 0; i < speeds; i++)
        {
            state.FloppySpeed[i] = reader.ReadInt32();
            if (state.FloppySpeed[i] < 0) throw new InvalidDataException("Invalid mechanical speed.");
        }
        state.AudioPhase = reader.ReadInt32(); state.SpeakerLeft = reader.ReadDouble(); state.SpeakerRight = reader.ReadDouble();
        int samples = ReadNativeCount(reader, 2);
        if ((samples & 1) != 0) throw new InvalidDataException("Incomplete stereo sample.");
        state.Audio = new short[samples];
        for (int i = 0; i < samples; i++) state.Audio[i] = reader.ReadInt16();
        state.Chip = reader.ReadBytes(ReadNativeCount(reader, 1));
        state.Board = reader.ReadBytes(ReadNativeCount(reader, 1));
        state.Keyboard = reader.ReadBytes(ReadNativeCount(reader, 1));
        state.Cmos = reader.ReadBytes(ReadNativeCount(reader, 1));
        if (stream.Position != stream.Length || state.LastBusTicks <= 0 || state.MasterTicks < 0 ||
            state.CpuPhase < 0 || state.CpuPhase >= _cpuClockHz || state.DmaTicks < 0 ||
            state.DmaTicks > Math.Max(A3020BoardConstants.DmaBurstMemoryCycles, A3020BoardConstants.RefreshMemoryCycles) * _memoryMasterTicks ||
            state.AudioPhase < 0 || state.AudioPhase >= A3020BoardConstants.MasterClockHz ||
            !double.IsFinite(state.LastFrameSeconds) || state.LastFrameSeconds < 0 ||
            !double.IsFinite(state.SpeakerLeft) || !double.IsFinite(state.SpeakerRight) ||
            !_integrated.CanLoadContext(state.Chip) || !_arm250Board.CanLoadContext(state.Board) ||
            !_keyboard.CanLoadContext(state.Keyboard) || !_cmos.CanLoadContext(state.Cmos))
            throw new InvalidDataException("Invalid ARM250 machine state.");
        return state;
    }

    internal void LoadNativeContext(ReadOnlySpan<byte> context)
    {
        var state = ParseNativeContext(context);
        _arm250Board!.LoadContext(state.Board);
        _keyboard.LoadContext(state.Keyboard); _cmos.LoadContext(state.Cmos);
        _integrated!.LoadContext(state.Chip);
        _lastBusMasterTicks = state.LastBusTicks; _mergeInternalCyclePending = state.Merge;
        _masterTicks = state.MasterTicks; _cpuPhase = state.CpuPhase;
        _dmaTicks = state.DmaTicks; _refreshTicks = state.RefreshTicks;
        _busLocked = state.BusLocked; _cpuBusBusy = state.CpuBusy; _break = state.Break;
        _lastFrameSeconds = state.LastFrameSeconds; _floppyLatchA = state.LatchA; _floppyLatchB = state.LatchB;
        state.FloppySpeed.CopyTo(_floppySpeed, 0);
        _audioPhase = state.AudioPhase; _speakerLeft = state.SpeakerLeft; _speakerRight = state.SpeakerRight;
        _audio.Clear(); _audio.AddRange(state.Audio);
    }

    private static bool ReadNativeFlag(BinaryReader reader)
    {
        byte flag = reader.ReadByte();
        if (flag > 1) throw new InvalidDataException("Invalid machine flag.");
        return flag != 0;
    }

    private static int ReadNativeCount(BinaryReader reader, int size)
    {
        int count = reader.ReadInt32();
        if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / size)
            throw new InvalidDataException("Invalid machine context count.");
        return count;
    }
}
