using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    private FloppyControllerWritePhase _writePhase;
    private int _writeGapCells;
    private int _writeCount;
    private ushort _writeCrc;
    private bool _writeClockPin;
    private bool _writtenDataWord;
    private bool _closeAfterWord;
    private byte GapByte => Mfm ? FloppyConstants.MfmGap : FloppyConstants.FmGap;
    private int SyncBytes => Mfm ? FloppyConstants.SyncMfmBytes : FloppyConstants.SyncFmBytes;
    private int Gap2Bytes => Mfm ? FloppyConstants.Gap2MfmBytes : FloppyConstants.Gap2FmBytes;

    private void BeginWriteField()
    {
        _phase = FloppyControllerPhase.Writing;
        _serialPhase = FloppyControllerSerialPhase.Write;
        _writer.DoubleDensity = Mfm;
        _writer.SetGate(false);
        _writePhase = FloppyControllerWritePhase.Sync;
        _writeCount = _offset = _hostOffset = 0;
        _hostDataReady = _closeAfterWord = _writtenDataWord = false;
        _length = FloppyConstants.MinimumSectorBytes << _size;
        _hostLength = _size == 0 && _parameters[FloppyConstants.LengthParameter] != 0
            ? Math.Min((int)_parameters[FloppyConstants.LengthParameter], FloppyConstants.MinimumSectorBytes) : _length;
        _writeGapCells = Gap2Bytes * FloppyConstants.EncodedCellsPerByte;
        SetRequest(true);
    }

    private void SetWritePhase(FloppyControllerWritePhase phase)
    {
        _writePhase = phase;
        _writeCount = 0;
    }

    private void QueueWord(byte value, FloppyControllerWriteWordKind kind = FloppyControllerWriteWordKind.Data) => _writer.TryQueue(value, kind);

    private void RepeatWord(byte value, int count, FloppyControllerWritePhase next,
        FloppyControllerWriteWordKind kind = FloppyControllerWriteWordKind.Data)
    {
        if (count == 0) { SetWritePhase(next); RequestWriteWord(); return; }
        QueueWord(value, kind);
        if (++_writeCount == count) SetWritePhase(next);
    }

    private void StartWriteCrc()
    {
        _writer.ResetCrc();
        _writer.CrcEnabled = true;
    }

    private void RequestWriteWord()
    {
        if (!Active || _resetAsserted) return;
        if (Formatting) { RequestFormatWord(); return; }
        switch (_writePhase)
        {
            case FloppyControllerWritePhase.Sync:
                _writer.CrcEnabled = false;
                RepeatWord(0, SyncBytes, Mfm ? FloppyControllerWritePhase.A1 : FloppyControllerWritePhase.Mark);
                break;
            case FloppyControllerWritePhase.A1:
                if (_writeCount == 0) StartWriteCrc();
                RepeatWord(FloppyConstants.SyncA1, FloppyConstants.MfmSyncWords, FloppyControllerWritePhase.Mark, FloppyControllerWriteWordKind.SyncA1);
                break;
            case FloppyControllerWritePhase.Mark:
                if (!Mfm) StartWriteCrc();
                QueueWord(_command == FloppyControllerCommand.WriteDeleted ? FloppyConstants.DeletedAddressMark : FloppyConstants.DataAddressMark,
                    Mfm ? FloppyControllerWriteWordKind.Data : FloppyControllerWriteWordKind.FmAddress);
                SetWritePhase(FloppyControllerWritePhase.Data);
                break;
            case FloppyControllerWritePhase.Data:
                if (!_terminalCount && _offset < _hostLength && !_hostDataReady) { Overrun(); return; }
                QueueWord(_hostDataReady ? _hostData : (byte)0);
                _hostDataReady = false;
                _offset++;
                _writtenDataWord = true;
                if (_offset == _length) SetWritePhase(FloppyControllerWritePhase.CrcHigh);
                else if (!_terminalCount && _offset < _hostLength) SetRequest(true);
                break;
            case FloppyControllerWritePhase.CrcHigh:
                _writeCrc = _writer.Crc;
                QueueWord((byte)(_writeCrc >> FloppyConstants.BitsPerByte));
                SetWritePhase(FloppyControllerWritePhase.CrcLow);
                break;
            case FloppyControllerWritePhase.CrcLow:
                QueueWord((byte)_writeCrc);
                SetWritePhase(FloppyControllerWritePhase.Tail);
                break;
            case FloppyControllerWritePhase.Tail:
                _writer.CrcEnabled = false;
                QueueWord(GapByte);
                _closeAfterWord = true;
                break;
        }
    }

    private void CompleteWriteWord()
    {
        if (_writtenDataWord) { _writtenBytes[_unit]++; _writtenDataWord = false; }
        if (!_closeAfterWord || !Active) return;
        _closeAfterWord = false;
        var generation = _generation;
        _writer.SetGate(false);
        if (generation != _generation || _resetAsserted) return;
        _writePhase = FloppyControllerWritePhase.Idle;
        FinishSector();
    }
}
