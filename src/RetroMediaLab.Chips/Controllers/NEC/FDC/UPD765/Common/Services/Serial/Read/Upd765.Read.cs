using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Functions.ErrorCode;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

public abstract partial class Upd765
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
        _syncGapCells = gapBytes * Upd765Constants.EncodedCellsPerByte;
        _reader.DoubleDensity = Mfm;
        _reader.Reset();
        _writer.DoubleDensity = Mfm;
        _indexCount = _idOffset = _crcOffset = 0;
        _wrongCylinder = 0;
        _sawId = false;
        _phase = Upd765Phase.SearchId;
        _serialPhase = Formatting || _command == Upd765Command.ReadTrack && _trackFields == 0
            ? Upd765SerialPhase.AwaitIndex : Upd765SerialPhase.SearchId;
    }

    private ushort MarkCrc(byte mark)
    {
        return Upd765Crc.Add(Mfm ? Upd765Constants.MfmSyncCrc : Upd765Constants.CrcInitial, mark);
    }

    private void ReceiveSerialByte(byte value, Upd765ReadWordKind kind, bool validClocks)
    {
        if (_syncGapCells > 0) return;
        switch (_serialPhase)
        {
            case Upd765SerialPhase.SearchId:
                if (_indexSkipClocks > 0) return;
                if (kind != Upd765ReadWordKind.AddressMark || value != Upd765Constants.IdAddressMark) return;
                _sawId = true;
                _idOffset = 0;
                _readCrc = MarkCrc(value);
                _fieldClocksValid = true;
                _serialPhase = Upd765SerialPhase.Id;
                break;
            case Upd765SerialPhase.Id:
                _id[_idOffset++] = value;
                _readCrc = Upd765Crc.Add(_readCrc, value);
                _fieldClocksValid &= validClocks;
                if (_idOffset == Upd765Constants.IdFieldBytes) IdentifierReceived();
                break;
            case Upd765SerialPhase.SearchData:
                if (kind != Upd765ReadWordKind.AddressMark) return;
                if (value == Upd765Constants.IdAddressMark) { FinishData(Upd765Constants.MissingAddressMark, Upd765Constants.MissingDataMark); return; }
                if (value is not (Upd765Constants.DataAddressMark or Upd765Constants.DeletedAddressMark)) return;
                _readCrc = MarkCrc(value);
                _fieldClocksValid = true;
                _controlMark = (value == Upd765Constants.DeletedAddressMark) != (_command == Upd765Command.ReadDeleted);
                if (_command == Upd765Command.ReadTrack) _controlMark = false;
                _skipField = _controlMark && (_parameters[0] & Upd765Constants.SkipDeleted) != 0;
                _offset = _hostOffset = _crcOffset = 0;
                _scanEqual = _scanSatisfied = true;
                _length = Upd765Constants.MinimumSectorBytes << _id[Upd765Constants.IdentifierSizeOffset];
                _hostLength = !Scanning && _size == 0 && _parameters[Upd765Constants.LengthParameter] != 0
                    ? Math.Min((int)_parameters[Upd765Constants.LengthParameter], Upd765Constants.MinimumSectorBytes) : _length;
                _phase = Scanning ? Upd765Phase.Writing : Upd765Phase.Reading;
                _serialPhase = Upd765SerialPhase.Data;
                break;
            case Upd765SerialPhase.Data:
                if (_request) { Overrun(); return; }
                _readCrc = Upd765Crc.Add(_readCrc, value);
                _fieldClocksValid &= validClocks;
                _dataLatch = value;
                _offset++;
                if (_offset == _length) _serialPhase = Upd765SerialPhase.Crc;
                if (!_skipField && !_terminalCount && _offset <= _hostLength) SetRequest(true);
                break;
            case Upd765SerialPhase.Crc:
                if (_request)
                {
                    var generation = _generation;
                    Overrun(finalByte: true);
                    if (generation != _generation || !Active) return;
                }
                _readCrc = Upd765Crc.Add(_readCrc, value);
                _fieldClocksValid &= validClocks;
                if (++_crcOffset != Upd765Constants.CrcBytes) return;
                _dataError = !_skipField && (_readCrc != 0 || !_fieldClocksValid);
                if (_skipField)
                {
                    _controlMark = false;
                    if (AdvanceSectorAddress()) SearchSector(_parameters[Upd765Constants.GapParameter]);
                    else FinishData(Upd765Constants.EndOfCylinder);
                }
                else FinishSector();
                break;
        }
    }

    private void IdentifierReceived()
    {
        var cylinder = _id[Upd765Constants.IdentifierCylinderOffset];
        var head = _id[Upd765Constants.IdentifierHeadOffset];
        var record = _id[Upd765Constants.IdentifierRecordOffset];
        var size = _id[Upd765Constants.IdentifierSizeOffset];
        var badCrc = _readCrc != 0 || !_fieldClocksValid;
        if (_command == Upd765Command.ReadId)
        {
            _cylinder = cylinder; _logicalHead = head; _record = record; _size = size;
            FinishData(badCrc ? Upd765Constants.DataError : (byte)0);
            return;
        }
        var match = cylinder == _cylinder && head == _logicalHead && record == _record && size == _size;
        if (_command == Upd765Command.ReadTrack)
        {
            if (!match) _trackStatus1 |= Upd765Constants.NoData;
            if (badCrc) _trackStatus1 |= Upd765Constants.DataError;
            _cylinder = cylinder; _logicalHead = head; _record = record; _size = size;
        }
        else if (!match)
        {
            if (record == _record && head == _logicalHead && size == _size && cylinder != _cylinder)
                _wrongCylinder = (byte)(Upd765Constants.WrongCylinder | (cylinder == Upd765Constants.OpenBus ? Upd765Constants.BadCylinder : 0));
            _serialPhase = Upd765SerialPhase.SearchId;
            return;
        }
        else if (badCrc) { FinishData(Upd765Constants.DataError); return; }
        _wrongCylinder = 0;
        if (size > Upd765Constants.MaximumSizeCode) { FinishData(Upd765Constants.NoData); return; }
        _indexCount = 0;
        if (WriteCommand) BeginWriteField();
        else
        {
            _syncGapCells = (Mfm ? Upd765Constants.ReadBlankMfmBytes : Upd765Constants.ReadBlankFmBytes) * Upd765Constants.EncodedCellsPerByte;
            _serialPhase = Upd765SerialPhase.SearchData;
        }
    }
}
