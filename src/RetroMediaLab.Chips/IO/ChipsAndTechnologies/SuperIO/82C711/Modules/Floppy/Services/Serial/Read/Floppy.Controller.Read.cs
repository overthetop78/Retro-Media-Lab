using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Functions.ErrorCode;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    private int _syncGapCells;
    private int _indexCount;
    private int _idOffset;
    private int _crcOffset;
    private ushort _readCrc;
    private bool _fieldClocksValid;
    private bool _sawId;
    private bool _skipField;
    private byte _wrongCylinder;

    private void SearchSector(int gapBytes = 0)
    {
        _syncGapCells = gapBytes * FloppyConstants.EncodedCellsPerByte;
        _reader.DoubleDensity = Mfm;
        _reader.Reset();
        _writer.DoubleDensity = Mfm;
        _indexCount = _idOffset = _crcOffset = 0;
        _wrongCylinder = 0;
        _sawId = false;
        _phase = FloppyControllerPhase.SearchId;
        _serialPhase = Formatting || _command == FloppyControllerCommand.ReadTrack && _trackFields == 0
            ? FloppyControllerSerialPhase.AwaitIndex : FloppyControllerSerialPhase.SearchId;
    }

    private ushort MarkCrc(byte mark)
    {
        return FloppyControllerCrc.Add(Mfm ? FloppyConstants.MfmSyncCrc : FloppyConstants.CrcInitial, mark);
    }

    private void ReceiveSerialByte(byte value, FloppyControllerReadWordKind kind, bool validClocks)
    {
        if (_syncGapCells > 0) return;
        switch (_serialPhase)
        {
            case FloppyControllerSerialPhase.SearchId:
                if (_indexSkipClocks > 0) return;
                if (kind != FloppyControllerReadWordKind.AddressMark || value != FloppyConstants.IdAddressMark) return;
                _sawId = true;
                _idOffset = 0;
                _readCrc = MarkCrc(value);
                _fieldClocksValid = true;
                _serialPhase = FloppyControllerSerialPhase.Id;
                break;
            case FloppyControllerSerialPhase.Id:
                _id[_idOffset++] = value;
                _readCrc = FloppyControllerCrc.Add(_readCrc, value);
                _fieldClocksValid &= validClocks;
                if (_idOffset == FloppyConstants.IdFieldBytes) IdentifierReceived();
                break;
            case FloppyControllerSerialPhase.SearchData:
                if (kind != FloppyControllerReadWordKind.AddressMark) return;
                if (value == FloppyConstants.IdAddressMark) { FinishData(FloppyConstants.MissingAddressMark, FloppyConstants.MissingDataMark); return; }
                if (value is not (FloppyConstants.DataAddressMark or FloppyConstants.DeletedAddressMark)) return;
                _readCrc = MarkCrc(value);
                _fieldClocksValid = true;
                _controlMark = (value == FloppyConstants.DeletedAddressMark) != (_command == FloppyControllerCommand.ReadDeleted);
                if (_command == FloppyControllerCommand.ReadTrack) _controlMark = false;
                _skipField = _controlMark && (_parameters[0] & FloppyConstants.SkipDeleted) != 0;
                _offset = _hostOffset = _crcOffset = 0;
                _scanEqual = _scanSatisfied = true;
                _length = FloppyConstants.MinimumSectorBytes << _id[FloppyConstants.IdentifierSizeOffset];
                _hostLength = !Scanning && _size == 0 && _parameters[FloppyConstants.LengthParameter] != 0
                    ? Math.Min((int)_parameters[FloppyConstants.LengthParameter], FloppyConstants.MinimumSectorBytes) : _length;
                _phase = Scanning ? FloppyControllerPhase.Writing : FloppyControllerPhase.Reading;
                _serialPhase = FloppyControllerSerialPhase.Data;
                break;
            case FloppyControllerSerialPhase.Data:
                if (_request) { Overrun(); return; }
                _readCrc = FloppyControllerCrc.Add(_readCrc, value);
                _fieldClocksValid &= validClocks;
                _dataLatch = value;
                _offset++;
                if (_offset == _length) _serialPhase = FloppyControllerSerialPhase.Crc;
                if (!_skipField && !_terminalCount && _offset <= _hostLength) SetRequest(true);
                break;
            case FloppyControllerSerialPhase.Crc:
                if (_request)
                {
                    var generation = _generation;
                    Overrun(finalByte: true);
                    if (generation != _generation || !Active) return;
                }
                _readCrc = FloppyControllerCrc.Add(_readCrc, value);
                _fieldClocksValid &= validClocks;
                if (++_crcOffset != FloppyConstants.CrcBytes) return;
                _dataError = !_skipField && (_readCrc != 0 || !_fieldClocksValid);
                if (_skipField)
                {
                    _controlMark = false;
                    if (AdvanceSectorAddress()) SearchSector(_parameters[FloppyConstants.GapParameter]);
                    else FinishData(FloppyConstants.EndOfCylinder);
                }
                else FinishSector();
                break;
        }
    }

    private void IdentifierReceived()
    {
        var cylinder = _id[FloppyConstants.IdentifierCylinderOffset];
        var head = _id[FloppyConstants.IdentifierHeadOffset];
        var record = _id[FloppyConstants.IdentifierRecordOffset];
        var size = _id[FloppyConstants.IdentifierSizeOffset];
        var badCrc = _readCrc != 0 || !_fieldClocksValid;
        if (_command == FloppyControllerCommand.ReadId)
        {
            _cylinder = cylinder; _logicalHead = head; _record = record; _size = size;
            FinishData(badCrc ? FloppyConstants.DataError : (byte)0);
            return;
        }
        var match = cylinder == _cylinder && head == _logicalHead && record == _record && size == _size;
        if (_command == FloppyControllerCommand.ReadTrack)
        {
            if (!match) _trackStatus1 |= FloppyConstants.NoData;
            if (badCrc) _trackStatus1 |= FloppyConstants.DataError;
            _cylinder = cylinder; _logicalHead = head; _record = record; _size = size;
        }
        else if (!match)
        {
            if (record == _record && head == _logicalHead && size == _size && cylinder != _cylinder)
                _wrongCylinder = (byte)(FloppyConstants.WrongCylinder | (cylinder == FloppyConstants.OpenBus ? FloppyConstants.BadCylinder : 0));
            _serialPhase = FloppyControllerSerialPhase.SearchId;
            return;
        }
        else if (badCrc) { FinishData(FloppyConstants.DataError); return; }
        _wrongCylinder = 0;
        if (size > FloppyConstants.MaximumSizeCode) { FinishData(FloppyConstants.NoData); return; }
        _indexCount = 0;
        if (WriteCommand) BeginWriteField();
        else
        {
            _syncGapCells = (Mfm ? FloppyConstants.ReadBlankMfmBytes : FloppyConstants.ReadBlankFmBytes) * FloppyConstants.EncodedCellsPerByte;
            _serialPhase = FloppyControllerSerialPhase.SearchData;
        }
    }
}
