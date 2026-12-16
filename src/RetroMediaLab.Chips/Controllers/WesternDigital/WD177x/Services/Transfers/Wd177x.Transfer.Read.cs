using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private ushort FieldCrc(byte mark) => Wd177xCrc.Add(DoubleDensity ? C.MfmCrcInitial : C.CrcInitial, mark);
    private void ReceiveData(byte value)
    {
        if (_drq) _errors |= C.LostData;
        _data = value;
        SetInterrupts(_irq, true);
    }
    private void ReceiveByte(byte value, Wd177xReadWordKind kind, bool validClocks)
    {
        var mark = kind == Wd177xReadWordKind.AddressMark;
        if (_phase == Phase.ReadTrack) { ReceiveData(value); return; }
        if (_phase == Phase.SearchId)
        {
            if (!mark || value != C.IdAddressMark) return;
            _idOffset = 0;
            _crc = FieldCrc(value);
            _phase = Phase.ReadId;
            return;
        }
        if (_phase == Phase.ReadId)
        {
            if (_idOffset < C.IdBytes) _id[_idOffset] = value;
            _crc = Wd177xCrc.Add(_crc, value);
            if (!_verify && (_command & C.CommandMask) == C.ReadAddressCommand) ReceiveData(value);
            if (++_idOffset < C.IdBytes + C.CrcBytes) return;
            if (!_verify && (_command & C.CommandMask) == C.ReadAddressCommand)
            {
                _sector = _id[C.IdCylinder];
                if (_crc != 0) _errors |= C.CrcError;
                _phase = Phase.AddressTail;
                _timer = ByteClocks;
                return;
            }
            if (_id[C.IdCylinder] != _track || !_verify && _id[C.IdSector] != _sector)
            { _phase = Phase.SearchId; return; }
            if (_crc != 0)
            {
                if (_verify) Complete(C.CrcError | C.NotFound);
                else { _errors |= C.CrcError; _phase = Phase.SearchId; }
                return;
            }
            _errors &= unchecked((byte)~C.CrcError);
            if (_verify) { Complete(); return; }
            _remaining = C.SectorSizeBase << (_id[C.IdSize] & C.SectorSizeMask);
            if (CommandWrites)
            {
                _phase = Phase.WriteGap;
                _writeGapBytes = 0;
                _timer = ByteClocks;
            }
            else
            {
                _phase = Phase.SearchData;
                _searchBytes = DoubleDensity ? C.MfmDataSearchBytes : C.FmDataSearchBytes;
            }
            return;
        }
        if (_phase == Phase.SearchData)
        {
            if (mark && value is >= C.FirstDataAddressMark and <= C.LastDataAddressMark)
            {
                _crc = FieldCrc(value);
                _errors = (byte)((_errors & ~C.RecordType) | ((value & C.DeletedMarkMask) == 0 ? C.RecordType : 0));
                _phase = Phase.ReadData;
            }
            else if (--_searchBytes == 0) _phase = Phase.SearchId;
            return;
        }
        if (_phase == Phase.ReadData)
        {
            ReceiveData(value);
            _crc = Wd177xCrc.Add(_crc, value);
            if (--_remaining != 0) return;
            _phase = Phase.ReadDataCrc;
            _remaining = C.CrcBytes;
            return;
        }
        if (_phase != Phase.ReadDataCrc) return;
        if (_drq) _errors |= C.LostData;
        _crc = Wd177xCrc.Add(_crc, value);
        if (--_remaining != 0) return;
        if (_crc != 0) { Complete(C.CrcError); return; }
        FinishSector();
    }
}
