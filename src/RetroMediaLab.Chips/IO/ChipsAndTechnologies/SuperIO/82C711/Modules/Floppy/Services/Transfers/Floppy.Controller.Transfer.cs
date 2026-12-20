using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    private byte ConsumeRead()
    {
        if (_phase != FloppyControllerPhase.Reading || !_request)
            return FloppyConstants.OpenBus;

        byte value = _dataLatch;

        _readBytes[_unit]++;
        _hostOffset++;
        _terminalCount |= _tcPin;

        SetRequest(false);

        return value;
    }

    private void ConsumeWrite(byte value)
    {
        if (_phase != FloppyControllerPhase.Writing || !_request)
            return;

        if (Scanning)
        {
            _readBytes[_unit]++;

            if (_dataLatch != FloppyConstants.ScanMask &&
                value != FloppyConstants.ScanMask)
            {
                _scanEqual &= _dataLatch == value;

                _scanSatisfied &= _command switch
                {
                    FloppyControllerCommand.ScanLowEqual =>
                        _dataLatch <= value,

                    FloppyControllerCommand.ScanHighEqual =>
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
        var original = _model == FloppyControllerModel.FloppyControllerA;
        if (original && finalByte && !Scanning)
        {
            _stickyDrq = !_drives.NonDma && !_dmaSuppressed;
            SetRequest(false);
            return;
        }
        _stickyDrq = original && !_drives.NonDma && !_dmaSuppressed;
        FinishData(FloppyConstants.Overrun);
    }

    private void FinishSector()
    {
        if (_command == FloppyControllerCommand.ReadTrack)
        {
            if (_dataError) { _trackStatus1 |= FloppyConstants.DataError; _trackStatus2 |= FloppyConstants.DataFieldError; }
            _trackFields++;
            _record++;
            if (_terminalCount || _trackFields >= _parameters[FloppyConstants.EndParameter])
                FinishData((byte)(_trackStatus1 | (_terminalCount ? 0 : FloppyConstants.EndOfCylinder)), _trackStatus2);
            else SearchSector(NextSearchGapBytes);
            return;
        }
        if (_dataError) { FinishData(FloppyConstants.DataError, (byte)(FloppyConstants.DataFieldError | (_controlMark ? FloppyConstants.ControlMark : 0))); return; }
        if (_controlMark) { FinishData(detail: FloppyConstants.ControlMark); return; }
        if (Scanning)
        {
            if (_scanSatisfied) { FinishData(detail: _scanEqual ? FloppyConstants.ScanEqualHit : (byte)0); return; }
            if (_terminalCount) { FinishData(detail: FloppyConstants.ScanNotSatisfied); return; }
            if (_record >= _parameters[FloppyConstants.EndParameter])
            {
                if ((_parameters[0] & FloppyConstants.MultiTrack) != 0 && _head == 0)
                { _head = _logicalHead = 1; _record = FloppyConstants.FirstSectorNumber; }
                else { FinishData(FloppyConstants.EndOfCylinder, FloppyConstants.ScanNotSatisfied); return; }
            }
            else _record += _parameters[FloppyConstants.LengthParameter];
            SearchSector(NextSearchGapBytes);
            return;
        }
        var more = AdvanceSectorAddress();
        if (_terminalCount) FinishData();
        else if (!more) FinishData(FloppyConstants.EndOfCylinder);
        else SearchSector(NextSearchGapBytes);
    }

    private int NextSearchGapBytes => Math.Max(0,
        _parameters[FloppyConstants.GapParameter] - (WriteCommand ? FloppyConstants.WriteTailBytes : 0));

    private bool AdvanceSectorAddress()
    {
        var end = _record == _parameters[FloppyConstants.EndParameter];
        var multi = (_parameters[0] & FloppyConstants.MultiTrack) != 0;
        var nextSide = end && multi && _head == 0;
        if (!end) _record++;
        else
        {
            _record = FloppyConstants.FirstSectorNumber;
            if (multi) _logicalHead ^= FloppyConstants.LowBit;
            if (nextSide) _head = 1;
            else _cylinder++;
        }
        return !end || nextSide;
    }
}
