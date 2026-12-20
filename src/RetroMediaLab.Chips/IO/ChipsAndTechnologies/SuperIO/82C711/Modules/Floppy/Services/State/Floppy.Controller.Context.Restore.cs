using System.IO;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    internal ContextState ReadContext(scoped ref FloppyControllerContextReader reader)
    {
        var state = new ContextState();
        state._busDataRegister = reader.ReadBoolean();
        state._busDma = reader.ReadBoolean();
        state._busReadAccess = (FloppyControllerBusAccess)reader.ReadInt32();
        state._busReading = reader.ReadBoolean();
        state._busReadOffset = reader.ReadInt32();
        state._busReadValue = reader.ReadByte();
        state._busWriteValue = reader.ReadByte();
        state._busWriting = reader.ReadBoolean();
        state._clock = reader.ReadInt32();
        state._closeAfterWord = reader.ReadBoolean();
        state._command = (FloppyControllerCommand)reader.ReadInt32();
        state._controlMark = reader.ReadBoolean();
        state._crcOffset = reader.ReadInt32();
        state._cylinder = reader.ReadByte();
        state._dataError = reader.ReadBoolean();
        state._dataLatch = reader.ReadByte();
        state._delay = reader.ReadInt64();
        state._dmaAcknowledged = reader.ReadBoolean();
        state._dmaSuppressed = reader.ReadBoolean();
        state._drivePreparationWaiting = reader.ReadBoolean();
        state._expected = reader.ReadInt32();
        state._faultReset = reader.ReadBoolean();
        state._fieldClocksValid = reader.ReadBoolean();
        state._formatId = reader.ReadValues<byte>(_formatId.Length);
        state._head = reader.ReadInt32();
        state._hostData = reader.ReadByte();
        state._hostDataReady = reader.ReadBoolean();
        state._hostLength = reader.ReadInt32();
        state._hostOffset = reader.ReadInt32();
        state._id = reader.ReadValues<byte>(_id.Length);
        state._idOffset = reader.ReadInt32();
        state._indexCount = reader.ReadInt32();
        state._indexPin = reader.ReadBoolean();
        state._indexSkipClocks = reader.ReadInt64();
        state._irq = reader.ReadBoolean();
        state._length = reader.ReadInt32();
        state._loaded = reader.ReadValues<bool>(_loaded.Length);
        state._logicalHead = reader.ReadByte();
        state._mfmOutput = reader.ReadBoolean();
        state._model = (FloppyControllerModel)reader.ReadInt32();
        state._offset = reader.ReadInt32();
        state._parameterCount = reader.ReadInt32();
        state._parameters = reader.ReadValues<byte>(_parameters.Length);
        state._phase = (FloppyControllerPhase)reader.ReadInt32();
        state._powerDelay = reader.ReadInt64();
        state._powerState = (FloppyControllerPowerState)reader.ReadInt32();
        state._rate = (FloppyControllerDataRate)reader.ReadInt32();
        state._readBytes = reader.ReadValues<long>(_readBytes.Length);
        state._readCrc = reader.ReadUInt16();
        state._record = reader.ReadByte();
        state._registerTicks = reader.ReadInt64();
        state._request = reader.ReadBoolean();
        state._resetAsserted = reader.ReadBoolean();
        state._resultCount = reader.ReadInt32();
        state._resultInterrupt = reader.ReadBoolean();
        state._resultOffset = reader.ReadInt32();
        state._results = reader.ReadValues<byte>(_results.Length);
        state._sawId = reader.ReadBoolean();
        state._scanEqual = reader.ReadBoolean();
        state._scanSatisfied = reader.ReadBoolean();
        state._serialPhase = (FloppyControllerSerialPhase)reader.ReadInt32();
        state._size = reader.ReadByte();
        state._skipField = reader.ReadBoolean();
        state._stickyDrq = reader.ReadBoolean();
        state._syncGapCells = reader.ReadInt32();
        state._tcPin = reader.ReadBoolean();
        state._terminalCount = reader.ReadBoolean();
        state._trackFields = reader.ReadInt32();
        state._trackStatus1 = reader.ReadByte();
        state._trackStatus2 = reader.ReadByte();
        state._unit = reader.ReadInt32();
        state._unload = reader.ReadValues<long>(_unload.Length);
        state._writeClockPin = reader.ReadBoolean();
        state._writeCount = reader.ReadInt32();
        state._writeCrc = reader.ReadUInt16();
        state._writeGapCells = reader.ReadInt32();
        state._writePhase = (FloppyControllerWritePhase)reader.ReadInt32();
        state._writtenBytes = reader.ReadValues<long>(_writtenBytes.Length);
        state._writtenDataWord = reader.ReadBoolean();
        state._wrongCylinder = reader.ReadByte();
        if (!Enum.IsDefined(state._busReadAccess)
            || state._clock != _clock
            || (uint)state._command > FloppyConstants.CommandMask
            || state._model != _model
            || !Enum.IsDefined(state._phase)
            || !Enum.IsDefined(state._powerState)
            || !Enum.IsDefined(state._rate)
            || state._registerTicks != _registerTicks
            || !Enum.IsDefined(state._serialPhase)
            || !Enum.IsDefined(state._writePhase)
            || (uint)state._unit >= FloppyConstants.DriveCount
            || (uint)state._head > 1
            || (uint)state._parameterCount > _parameters.Length
            || (uint)state._expected > _parameters.Length
            || (uint)state._resultCount > _results.Length
            || (uint)state._resultOffset > state._resultCount
            || (uint)state._idOffset > _id.Length
            || state._delay < 0 || state._powerDelay < 0 || state._indexSkipClocks < 0
            || state._syncGapCells < 0 || state._writeGapCells < 0
            || state._length < 0 || state._hostLength < 0 || state._offset < 0 || state._hostOffset < 0
            || (uint)state._crcOffset > FloppyConstants.CrcBytes || state._indexCount < 0 || state._writeCount < 0 || state._trackFields < 0
            || state._serialPhase == FloppyControllerSerialPhase.Id && state._idOffset >= FloppyConstants.IdFieldBytes
            || state._serialPhase == FloppyControllerSerialPhase.Data && (state._length == 0 || state._offset >= state._length)
            || state._serialPhase == FloppyControllerSerialPhase.Crc && (state._crcOffset >= FloppyConstants.CrcBytes || state._offset != state._length)
            || state._serialPhase is FloppyControllerSerialPhase.Data or FloppyControllerSerialPhase.Crc or FloppyControllerSerialPhase.Write
                && (state._hostLength > state._length || state._hostOffset > state._hostLength)
            || state._serialPhase == FloppyControllerSerialPhase.Write && state._offset > state._length
            || state._serialPhase == FloppyControllerSerialPhase.Format && (state._offset > FloppyConstants.IdentifierBytes
                || state._writePhase == FloppyControllerWritePhase.FormatId && state._offset >= FloppyConstants.IdentifierBytes)
            || state._busReading && state._busWriting
            || state._busReadAccess == FloppyControllerBusAccess.Result && (uint)state._busReadOffset >= _results.Length)
            throw new InvalidDataException("Invalid FloppyController context.");
        for (int unit = 0; unit < state._unload.Length; unit++)
            if (state._unload[unit] < 0) throw new InvalidDataException("Invalid head-unload delay.");
        state.Reader = _reader.ReadContext(ref reader);
        state.Writer = _writer.ReadContext(ref reader);
        state.Drives = _drives.ReadContext(ref reader);
        return state;
    }

    internal void RestoreContext(ContextState state)
    {
        unchecked { _generation++; }
        _busDataRegister = state._busDataRegister;
        _busDma = state._busDma;
        _busReadAccess = state._busReadAccess;
        _busReading = state._busReading;
        _busReadOffset = state._busReadOffset;
        _busReadValue = state._busReadValue;
        _busWriteValue = state._busWriteValue;
        _busWriting = state._busWriting;
        _closeAfterWord = state._closeAfterWord;
        _command = state._command;
        _controlMark = state._controlMark;
        _crcOffset = state._crcOffset;
        _cylinder = state._cylinder;
        _dataError = state._dataError;
        _dataLatch = state._dataLatch;
        _delay = state._delay;
        _dmaAcknowledged = state._dmaAcknowledged;
        _dmaSuppressed = state._dmaSuppressed;
        _drivePreparationWaiting = state._drivePreparationWaiting;
        _expected = state._expected;
        _faultReset = state._faultReset;
        _fieldClocksValid = state._fieldClocksValid;
        state._formatId.CopyTo(_formatId);
        _head = state._head;
        _hostData = state._hostData;
        _hostDataReady = state._hostDataReady;
        _hostLength = state._hostLength;
        _hostOffset = state._hostOffset;
        state._id.CopyTo(_id);
        _idOffset = state._idOffset;
        _indexCount = state._indexCount;
        _indexPin = state._indexPin;
        _indexSkipClocks = state._indexSkipClocks;
        _irq = state._irq;
        _length = state._length;
        state._loaded.CopyTo(_loaded);
        _logicalHead = state._logicalHead;
        _mfmOutput = state._mfmOutput;
        _offset = state._offset;
        _parameterCount = state._parameterCount;
        state._parameters.CopyTo(_parameters);
        _phase = state._phase;
        _powerDelay = state._powerDelay;
        _powerState = state._powerState;
        _rate = state._rate;
        state._readBytes.CopyTo(_readBytes);
        _readCrc = state._readCrc;
        _record = state._record;
        _request = state._request;
        _resetAsserted = state._resetAsserted;
        _resultCount = state._resultCount;
        _resultInterrupt = state._resultInterrupt;
        _resultOffset = state._resultOffset;
        state._results.CopyTo(_results);
        _sawId = state._sawId;
        _scanEqual = state._scanEqual;
        _scanSatisfied = state._scanSatisfied;
        _serialPhase = state._serialPhase;
        _size = state._size;
        _skipField = state._skipField;
        _stickyDrq = state._stickyDrq;
        _syncGapCells = state._syncGapCells;
        _tcPin = state._tcPin;
        _terminalCount = state._terminalCount;
        _trackFields = state._trackFields;
        _trackStatus1 = state._trackStatus1;
        _trackStatus2 = state._trackStatus2;
        _unit = state._unit;
        state._unload.CopyTo(_unload);
        _writeClockPin = state._writeClockPin;
        _writeCount = state._writeCount;
        _writeCrc = state._writeCrc;
        _writeGapCells = state._writeGapCells;
        _writePhase = state._writePhase;
        state._writtenBytes.CopyTo(_writtenBytes);
        _writtenDataWord = state._writtenDataWord;
        _wrongCylinder = state._wrongCylinder;
        _reader.RestoreContext(state.Reader);
        _writer.RestoreContext(state.Writer);
        _drives.RestoreContext(state.Drives);
    }
}
