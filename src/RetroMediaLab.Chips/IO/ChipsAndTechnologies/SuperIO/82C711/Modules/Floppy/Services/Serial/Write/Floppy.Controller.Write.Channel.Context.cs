using System.IO;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyControllerWriteChannel
{
    internal ref struct ContextState
    {
        internal int _cells;
        internal bool _clock;
        internal bool _doubleDensity;
        internal ulong _fallAt;
        internal bool _fallPending;
        internal bool _gate;
        internal ulong _halfClocks;
        internal bool _havePulse;
        internal ulong _outputAt;
        internal bool _outputBit;
        internal bool _outputPending;
        internal bool _previousData;
        internal int _pulseDistance;
        internal bool _queued;
        internal FloppyControllerWriteWordKind _queuedKind;
        internal byte _queuedValue;
        internal ushort _word;
        internal bool _wordComplete;
        internal ushort Crc;
        internal bool CrcEnabled;
        internal FloppyControllerPrecompensation Precompensation;
        internal bool WriteData;
        internal bool WriteEnable;
    }

    internal void WriteContext(ref FloppyControllerContextWriter writer)
    {
        writer.Write(_cells);
        writer.Write(_clock);
        writer.Write(_doubleDensity);
        writer.Write(_fallAt);
        writer.Write(_fallPending);
        writer.Write(_gate);
        writer.Write(_halfClocks);
        writer.Write(_havePulse);
        writer.Write(_outputAt);
        writer.Write(_outputBit);
        writer.Write(_outputPending);
        writer.Write(_previousData);
        writer.Write(_pulseDistance);
        writer.Write(_queued);
        writer.Write((int)_queuedKind);
        writer.Write(_queuedValue);
        writer.Write(_word);
        writer.Write(_wordComplete);
        writer.Write(Crc);
        writer.Write(CrcEnabled);
        writer.Write((int)Precompensation);
        writer.Write(WriteData);
        writer.Write(WriteEnable);
    }

    internal ContextState ReadContext(scoped ref FloppyControllerContextReader reader)
    {
        var state = new ContextState();
        state._cells = reader.ReadInt32();
        state._clock = reader.ReadBoolean();
        state._doubleDensity = reader.ReadBoolean();
        state._fallAt = reader.ReadUInt64();
        state._fallPending = reader.ReadBoolean();
        state._gate = reader.ReadBoolean();
        state._halfClocks = reader.ReadUInt64();
        state._havePulse = reader.ReadBoolean();
        state._outputAt = reader.ReadUInt64();
        state._outputBit = reader.ReadBoolean();
        state._outputPending = reader.ReadBoolean();
        state._previousData = reader.ReadBoolean();
        state._pulseDistance = reader.ReadInt32();
        state._queued = reader.ReadBoolean();
        state._queuedKind = (FloppyControllerWriteWordKind)reader.ReadInt32();
        state._queuedValue = reader.ReadByte();
        state._word = reader.ReadUInt16();
        state._wordComplete = reader.ReadBoolean();
        state.Crc = reader.ReadUInt16();
        state.CrcEnabled = reader.ReadBoolean();
        state.Precompensation = (FloppyControllerPrecompensation)reader.ReadInt32();
        state.WriteData = reader.ReadBoolean();
        state.WriteEnable = reader.ReadBoolean();
        if (!Enum.IsDefined(state._queuedKind)
            || !Enum.IsDefined(state.Precompensation)
            || (uint)state._cells > FloppyConstants.EncodedCellsPerByte
            || state._outputPending && state._outputAt < state._halfClocks
            || state._fallPending && state._fallAt < state._halfClocks)
            throw new InvalidDataException("Invalid FloppyControllerWriteChannel context.");
        return state;
    }

    internal void RestoreContext(ContextState state)
    {
        unchecked { _generation++; }
        _cells = state._cells;
        _clock = state._clock;
        _doubleDensity = state._doubleDensity;
        _fallAt = state._fallAt;
        _fallPending = state._fallPending;
        _gate = state._gate;
        _halfClocks = state._halfClocks;
        _havePulse = state._havePulse;
        _outputAt = state._outputAt;
        _outputBit = state._outputBit;
        _outputPending = state._outputPending;
        _previousData = state._previousData;
        _pulseDistance = state._pulseDistance;
        _queued = state._queued;
        _queuedKind = state._queuedKind;
        _queuedValue = state._queuedValue;
        _word = state._word;
        _wordComplete = state._wordComplete;
        Crc = state.Crc;
        CrcEnabled = state.CrcEnabled;
        Precompensation = state.Precompensation;
        WriteData = state.WriteData;
        WriteEnable = state.WriteEnable;
    }
}
