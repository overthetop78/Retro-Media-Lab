using System.IO;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Services;

internal sealed partial class Sm51xCore
{
    internal int DividerPhase => _divider;
    internal bool DividerOverflowPending => _secondPending;
    internal byte[] CaptureDataMemory() => _ram.ToArray();

    internal void RestoreDataMemory(ReadOnlySpan<byte> memory)
    {
        if (_advancing) throw new InvalidOperationException();
        if (memory.Length != _ram.Length) throw new ArgumentException(nameof(memory));
        foreach (var value in memory)
            if (value > 15) throw new ArgumentOutOfRangeException(nameof(memory));
        memory.CopyTo(_ram);
    }

    internal void RestoreDividerPhase(int phase)
    {
        if (_advancing) throw new InvalidOperationException();
        if (phase is < 0 or > 32767) throw new ArgumentOutOfRangeException(nameof(phase));
        _divider = phase; _secondPending = false;
    }

    internal byte[] CaptureState()
    {
        if (_advancing) throw new InvalidOperationException();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(1); writer.Write((byte)_model); writer.Write(_rMask);
        int[] values = [_pc, _accumulator, _bank, _cell, _bankMask, _carry,
            _return0, _return1, _clockDivisor, _pendingTicks, _divider, _lcdTicks,
            _scan, _backplate, _lcdL, _lcdX, _blink, _r, _rOutput,
            _melodyAddress, _melodyStep, _melodyDuty, _melodyCount, _sOutput];
        foreach (var value in values) writer.Write(value);
        bool[] flags = [_skip, _previousLoad, _halted, _wake, _secondPending,
            _bleeder, _melodyEnabled, _melodyEnded, _waking];
        foreach (var flag in flags) writer.Write(flag);
        writer.Write(InstructionCount); writer.Write(IllegalInstructionCount);
        writer.Write(_ram); writer.Write(_program.Fingerprint);
        return stream.ToArray();
    }

    internal void RestoreState(ReadOnlySpan<byte> state)
    {
        if (_advancing) throw new InvalidOperationException();
        using var stream = new MemoryStream(state.ToArray(), false);
        using var reader = new BinaryReader(stream);
        var version = reader.ReadInt32();
        if (version != 1 || reader.ReadByte() != (byte)_model || reader.ReadInt32() != _rMask)
            throw new InvalidDataException();
        var values = new int[24];
        for (var index = 0; index < values.Length; index++) values[index] = reader.ReadInt32();
        int[] maxima = [4095,15,7,15,64,1,4095,4095,4,12,32767,31,255,15,15,15,15,15,3,255,31,3,30,255];
        for (var index = 0; index < values.Length; index++)
            if (values[index] < 0 || values[index] > maxima[index]) throw new InvalidDataException();
        if (values[4] is not (0 or 64) || values[8] is not (2 or 4)
            || (_model == Sm51xModel.Sm510 && values[8] != 2)) throw new InvalidDataException();
        var flags = new bool[9];
        for (var index = 0; index < flags.Length; index++)
        {
            var value = reader.ReadByte();
            if (value > 1) throw new InvalidDataException();
            flags[index] = value != 0;
        }
        if (flags[8] && (!flags[2] || values[9] == 0)) throw new InvalidDataException();
        var count = reader.ReadUInt64(); var illegal = reader.ReadUInt32();
        var memory = reader.ReadBytes(128); var fingerprint = reader.ReadBytes(32);
        if (memory.Length != 128 || !fingerprint.AsSpan().SequenceEqual(_program.Fingerprint)
            || stream.Position != stream.Length) throw new InvalidDataException();
        foreach (var value in memory) if (value > 15) throw new InvalidDataException();
        _pc = values[0]; _accumulator = values[1]; _bank = values[2]; _cell = values[3];
        _bankMask = values[4]; _carry = values[5]; _return0 = values[6]; _return1 = values[7];
        _clockDivisor = values[8]; _pendingTicks = values[9]; _divider = values[10]; _lcdTicks = values[11];
        _scan = values[12]; _backplate = values[13]; _lcdL = values[14]; _lcdX = values[15];
        _blink = values[16]; _r = values[17]; _rOutput = values[18]; _melodyAddress = values[19];
        _melodyStep = values[20]; _melodyDuty = values[21]; _melodyCount = values[22]; _sOutput = values[23];
        _skip = flags[0]; _previousLoad = flags[1]; _halted = flags[2]; _wake = flags[3];
        _secondPending = flags[4]; _bleeder = flags[5]; _melodyEnabled = flags[6];
        _melodyEnded = flags[7]; _waking = flags[8];
        InstructionCount = count; IllegalInstructionCount = illegal; memory.CopyTo(_ram, 0);
        _pins.WriteS((byte)_sOutput); _pins.WriteR((byte)_rOutput); UpdateLcd();
    }
}
