using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    private void BeginFormat()
    {
        _serialPhase = FloppyControllerSerialPhase.Format;
        _phase = FloppyControllerPhase.Writing;
        _writer.DoubleDensity = Mfm;
        _writer.CrcEnabled = false;
        _writer.SetGate(true);
        _hostDataReady = _writtenDataWord = _closeAfterWord = false;
        _offset = _hostOffset = 0;
        SetWritePhase(FloppyControllerWritePhase.FormatLead);
    }

    private void RequestFormatWord()
    {
        switch (_writePhase)
        {
            case FloppyControllerWritePhase.FormatLead:
                RepeatWord(GapByte, Mfm ? FloppyConstants.LeadMfmBytes : FloppyConstants.LeadFmBytes, FloppyControllerWritePhase.FormatIndexSync);
                break;
            case FloppyControllerWritePhase.FormatIndexSync:
                RepeatWord(0, SyncBytes, Mfm ? FloppyControllerWritePhase.FormatIndexC2 : FloppyControllerWritePhase.FormatIndexMark);
                break;
            case FloppyControllerWritePhase.FormatIndexC2:
                RepeatWord(FloppyConstants.SyncC2, FloppyConstants.MfmSyncWords, FloppyControllerWritePhase.FormatIndexMark, FloppyControllerWriteWordKind.SyncC2);
                break;
            case FloppyControllerWritePhase.FormatIndexMark:
                QueueWord(FloppyConstants.IndexAddressMark, Mfm ? FloppyControllerWriteWordKind.Data : FloppyControllerWriteWordKind.FmIndex);
                SetWritePhase(FloppyControllerWritePhase.FormatGap1);
                break;
            case FloppyControllerWritePhase.FormatGap1:
                RepeatWord(GapByte, Mfm ? FloppyConstants.Gap1MfmBytes : FloppyConstants.Gap1FmBytes, FloppyControllerWritePhase.FormatIdSync);
                break;
            case FloppyControllerWritePhase.FormatIdSync:
                _writer.CrcEnabled = false;
                if (_writeCount == 0) { _offset = 0; SetRequest(true); if (!Active) return; }
                RepeatWord(0, SyncBytes, Mfm ? FloppyControllerWritePhase.FormatIdA1 : FloppyControllerWritePhase.FormatIdMark);
                break;
            case FloppyControllerWritePhase.FormatIdA1:
                if (_writeCount == 0) StartWriteCrc();
                RepeatWord(FloppyConstants.SyncA1, FloppyConstants.MfmSyncWords, FloppyControllerWritePhase.FormatIdMark, FloppyControllerWriteWordKind.SyncA1);
                break;
            case FloppyControllerWritePhase.FormatIdMark:
                if (!Mfm) StartWriteCrc();
                QueueWord(FloppyConstants.IdAddressMark, Mfm ? FloppyControllerWriteWordKind.Data : FloppyControllerWriteWordKind.FmAddress);
                SetWritePhase(FloppyControllerWritePhase.FormatId);
                break;
            case FloppyControllerWritePhase.FormatId:
                if (!_hostDataReady) { Overrun(); return; }
                _formatId[_offset++] = _hostData;
                QueueWord(_hostData);
                _hostDataReady = false;
                if (_offset == FloppyConstants.IdentifierBytes) SetWritePhase(FloppyControllerWritePhase.FormatIdCrcHigh);
                else SetRequest(true);
                break;
            case FloppyControllerWritePhase.FormatIdCrcHigh:
                _writeCrc = _writer.Crc;
                QueueWord((byte)(_writeCrc >> FloppyConstants.BitsPerByte));
                SetWritePhase(FloppyControllerWritePhase.FormatIdCrcLow);
                break;
            case FloppyControllerWritePhase.FormatIdCrcLow:
                QueueWord((byte)_writeCrc);
                SetWritePhase(FloppyControllerWritePhase.FormatGap2);
                break;
            case FloppyControllerWritePhase.FormatGap2:
                _writer.CrcEnabled = false;
                RepeatWord(GapByte, Gap2Bytes, FloppyControllerWritePhase.FormatDataSync);
                break;
            case FloppyControllerWritePhase.FormatDataSync:
                RepeatWord(0, SyncBytes, Mfm ? FloppyControllerWritePhase.FormatDataA1 : FloppyControllerWritePhase.FormatDataMark);
                break;
            case FloppyControllerWritePhase.FormatDataA1:
                if (_writeCount == 0) StartWriteCrc();
                RepeatWord(FloppyConstants.SyncA1, FloppyConstants.MfmSyncWords, FloppyControllerWritePhase.FormatDataMark, FloppyControllerWriteWordKind.SyncA1);
                break;
            case FloppyControllerWritePhase.FormatDataMark:
                if (!Mfm) StartWriteCrc();
                QueueWord(FloppyConstants.DataAddressMark, Mfm ? FloppyControllerWriteWordKind.Data : FloppyControllerWriteWordKind.FmAddress);
                SetWritePhase(FloppyControllerWritePhase.FormatFill);
                break;
            case FloppyControllerWritePhase.FormatFill:
                _writtenDataWord = true;
                RepeatWord(_parameters[FloppyConstants.FormatFillParameter], FloppyConstants.MinimumSectorBytes << _parameters[FloppyConstants.FormatSizeParameter],
                    FloppyControllerWritePhase.FormatDataCrcHigh);
                break;
            case FloppyControllerWritePhase.FormatDataCrcHigh:
                _writeCrc = _writer.Crc;
                QueueWord((byte)(_writeCrc >> FloppyConstants.BitsPerByte));
                SetWritePhase(FloppyControllerWritePhase.FormatDataCrcLow);
                break;
            case FloppyControllerWritePhase.FormatDataCrcLow:
                QueueWord((byte)_writeCrc);
                SetWritePhase(FloppyControllerWritePhase.FormatGap3);
                break;
            case FloppyControllerWritePhase.FormatGap3:
                if (_writeCount == 0)
                {
                    _cylinder = _formatId[FloppyConstants.IdentifierCylinderOffset];
                    _logicalHead = _formatId[FloppyConstants.IdentifierHeadOffset];
                    _record = _formatId[FloppyConstants.IdentifierRecordOffset];
                    _size = _formatId[FloppyConstants.IdentifierSizeOffset];
                    _trackFields++;
                }
                _writer.CrcEnabled = false;
                RepeatWord(GapByte, _parameters[FloppyConstants.FormatGapParameter],
                    _trackFields == _parameters[FloppyConstants.FormatCountParameter] ? FloppyControllerWritePhase.FormatTail : FloppyControllerWritePhase.FormatIdSync);
                break;
            case FloppyControllerWritePhase.FormatTail:
                QueueWord(GapByte);
                break;
        }
    }
}
