using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

public abstract partial class Upd765
{
    private byte ConsumeRead()
    {
        if (_phase != Upd765Phase.Reading || !_request)
            return Upd765Constants.OpenBus;

        byte value = _dataLatch;

        _readBytes[_unit]++;
        _hostOffset++;
        _terminalCount |= _tcPin;

        SetRequest(false);

        return value;
    }

    private void ConsumeWrite(byte value)
    {
        if (_phase != Upd765Phase.Writing || !_request)
            return;

        if (Scanning)
        {
            _readBytes[_unit]++;

            if (_dataLatch != Upd765Constants.ScanMask &&
                value != Upd765Constants.ScanMask)
            {
                _scanEqual &= _dataLatch == value;

                _scanSatisfied &= _command switch
                {
                    Upd765Command.ScanLowEqual =>
                        _dataLatch <= value,

                    Upd765Command.ScanHighEqual =>
                        _dataLatch >= value,

                    _ => _dataLatch == value
                };
            }
        }
        else
        {
            _hostData = value;
            _hostDataReady = true;
        }

        _hostOffset++;

        if (!Formatting)
            _terminalCount |= _tcPin;

        SetRequest(false);
    }

    private void Overrun(bool finalByte = false)
    {
        var original = _model == Upd765Model.Upd765A;
        if (original && finalByte && !Scanning)
        {
            _stickyDrq = !_drives.NonDma && !_dmaSuppressed;
            SetRequest(false);
            return;
        }
        _stickyDrq = original && !_drives.NonDma && !_dmaSuppressed;
        FinishData(Upd765Constants.Overrun);
    }

    private void FinishSector()
    {
        if (_command == Upd765Command.ReadTrack)
        {
            if (_dataError) { _trackStatus1 |= Upd765Constants.DataError; _trackStatus2 |= Upd765Constants.DataFieldError; }
            _trackFields++;
            _record++;
            if (_terminalCount || _trackFields >= _parameters[Upd765Constants.EndParameter])
                FinishData((byte)(_trackStatus1 | (_terminalCount ? 0 : Upd765Constants.EndOfCylinder)), _trackStatus2);
            else SearchSector(NextSearchGapBytes);
            return;
        }
        if (_dataError) { FinishData(Upd765Constants.DataError, (byte)(Upd765Constants.DataFieldError | (_controlMark ? Upd765Constants.ControlMark : 0))); return; }
        if (_controlMark) { FinishData(detail: Upd765Constants.ControlMark); return; }
        if (Scanning)
        {
            if (_scanSatisfied) { FinishData(detail: _scanEqual ? Upd765Constants.ScanEqualHit : (byte)0); return; }
            if (_terminalCount) { FinishData(detail: Upd765Constants.ScanNotSatisfied); return; }
            if (_record >= _parameters[Upd765Constants.EndParameter])
            {
                if ((_parameters[0] & Upd765Constants.MultiTrack) != 0 && _head == 0)
                { _head = _logicalHead = 1; _record = Upd765Constants.FirstSectorNumber; }
                else { FinishData(Upd765Constants.EndOfCylinder, Upd765Constants.ScanNotSatisfied); return; }
            }
            else _record += _parameters[Upd765Constants.LengthParameter];
            SearchSector(NextSearchGapBytes);
            return;
        }
        var more = AdvanceSectorAddress();
        if (_terminalCount) FinishData();
        else if (!more) FinishData(Upd765Constants.EndOfCylinder);
        else SearchSector(NextSearchGapBytes);
    }

    private int NextSearchGapBytes => Math.Max(0,
        _parameters[Upd765Constants.GapParameter] - (WriteCommand ? Upd765Constants.WriteTailBytes : 0));

    private bool AdvanceSectorAddress()
    {
        var end = _record == _parameters[Upd765Constants.EndParameter];
        var multi = (_parameters[0] & Upd765Constants.MultiTrack) != 0;
        var nextSide = end && multi && _head == 0;
        if (!end) _record++;
        else
        {
            _record = Upd765Constants.FirstSectorNumber;
            if (multi) _logicalHead ^= Upd765Constants.LowBit;
            if (nextSide) _head = 1;
            else _cylinder++;
        }
        return !end || nextSide;
    }
}
