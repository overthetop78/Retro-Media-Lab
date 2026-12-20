using System.IO;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyControllerReadChannel
{
    internal ref struct ContextState
    {
        internal int _a1Run;
        internal bool _aligned;
        internal int _c2Run;
        internal int _cells;
        internal bool _doubleDensity;
        internal uint _history;
        internal bool _previousData;
        internal bool _pulse;
        internal bool _readData;
        internal bool _window;
        internal bool _windowKnown;
    }

    internal void WriteContext(ref FloppyControllerContextWriter writer)
    {
        writer.Write(_a1Run);
        writer.Write(_aligned);
        writer.Write(_c2Run);
        writer.Write(_cells);
        writer.Write(_doubleDensity);
        writer.Write(_history);
        writer.Write(_previousData);
        writer.Write(_pulse);
        writer.Write(_readData);
        writer.Write(_window);
        writer.Write(_windowKnown);
    }

    internal ContextState ReadContext(scoped ref FloppyControllerContextReader reader)
    {
        var state = new ContextState();
        state._a1Run = reader.ReadInt32();
        state._aligned = reader.ReadBoolean();
        state._c2Run = reader.ReadInt32();
        state._cells = reader.ReadInt32();
        state._doubleDensity = reader.ReadBoolean();
        state._history = reader.ReadUInt32();
        state._previousData = reader.ReadBoolean();
        state._pulse = reader.ReadBoolean();
        state._readData = reader.ReadBoolean();
        state._window = reader.ReadBoolean();
        state._windowKnown = reader.ReadBoolean();
        if ((uint)state._cells >= FloppyConstants.EncodedCellsPerByte
            || (uint)state._a1Run > FloppyConstants.MfmSyncWords
            || (uint)state._c2Run > FloppyConstants.MfmSyncWords)
            throw new InvalidDataException("Invalid FloppyControllerReadChannel context.");
        return state;
    }

    internal void RestoreContext(ContextState state)
    {
        unchecked { _resetGeneration++; }
        _a1Run = state._a1Run;
        _aligned = state._aligned;
        _c2Run = state._c2Run;
        _cells = state._cells;
        _doubleDensity = state._doubleDensity;
        _history = state._history;
        _previousData = state._previousData;
        _pulse = state._pulse;
        _readData = state._readData;
        _window = state._window;
        _windowKnown = state._windowKnown;
    }
}
