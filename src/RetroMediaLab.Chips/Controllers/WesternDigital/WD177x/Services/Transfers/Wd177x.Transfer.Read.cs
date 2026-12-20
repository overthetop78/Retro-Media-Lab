using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private ushort FieldCrc(byte mark) => Wd177xCrc.Add(DoubleDensity ? Wd177xConstants.MfmCrcInitial : Wd177xConstants.CrcInitial, mark);
    private void ReceiveData(byte value)
    {
        if (_drq) _errors |= Wd177xConstants.LostData;
        _data = value;
        SetInterrupts(_irq, true);
    }
    private void ReceiveByte(byte value, Wd177xReadWordKind kind, bool validClocks)
    {
        var mark = kind == Wd177xReadWordKind.AddressMark;
        if (_phase == Phase.ReadTrack) { ReceiveData(value); return; }
        if (_phase == Phase.SearchId)
        {
            if (!mark || value != Wd177xConstants.IdAddressMark) return;
            _idOffset = 0;
            _crc = FieldCrc(value);
            _phase = Phase.ReadId;
            return;
        }
        if (_phase == Phase.ReadId)
        {
            if (_idOffset < Wd177xConstants.IdBytes) _id[_idOffset] = value;
            _crc = Wd177xCrc.Add(_crc, value);
            if (!_verify && (_command & Wd177xConstants.CommandMask) == Wd177xConstants.ReadAddressCommand) ReceiveData(value);
            if (++_idOffset < Wd177xConstants.IdBytes + Wd177xConstants.CrcBytes) return;
            if (!_verify && (_command & Wd177xConstants.CommandMask) == Wd177xConstants.ReadAddressCommand)
            {
                _sector = _id[Wd177xConstants.IdCylinder];
                if (_crc != 0) _errors |= Wd177xConstants.CrcError;
                _phase = Phase.AddressTail;
                _timer = ByteClocks;
                return;
            }
            if (_id[Wd177xConstants.IdCylinder] != _track || !_verify && _id[Wd177xConstants.IdSector] != _sector)
            { _phase = Phase.SearchId; return; }
            if (_crc != 0)
            {
                if (_verify) Complete(Wd177xConstants.CrcError | Wd177xConstants.NotFound);
                else { _errors |= Wd177xConstants.CrcError; _phase = Phase.SearchId; }
                return;
            }
            _errors &= unchecked((byte)~Wd177xConstants.CrcError);
            if (_verify) { Complete(); return; }
            _remaining = Wd177xConstants.SectorSizeBase << (_id[Wd177xConstants.IdSize] & Wd177xConstants.SectorSizeMask);
            if (CommandWrites)
            {
                _phase = Phase.WriteGap;
                _writeGapBytes = 0;
                _timer = ByteClocks;
            }
            else
            {
                _phase = Phase.SearchData;
                _searchBytes = DoubleDensity ? Wd177xConstants.MfmDataSearchBytes : Wd177xConstants.FmDataSearchBytes;
            }
            return;
        }
        if (_phase == Phase.SearchData)
        {
            if (mark && value is >= Wd177xConstants.FirstDataAddressMark and <= Wd177xConstants.LastDataAddressMark)
            {
                _crc = FieldCrc(value);
                _errors = (byte)((_errors & ~Wd177xConstants.RecordType) | ((value & Wd177xConstants.DeletedMarkMask) == 0 ? Wd177xConstants.RecordType : 0));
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
            _remaining = Wd177xConstants.CrcBytes;
            return;
        }
        if (_phase != Phase.ReadDataCrc) return;
        if (_drq) _errors |= Wd177xConstants.LostData;
        _crc = Wd177xCrc.Add(_crc, value);
        if (--_remaining != 0) return;
        if (_crc != 0) { Complete(Wd177xConstants.CrcError); return; }
        FinishSector();
    }
}
