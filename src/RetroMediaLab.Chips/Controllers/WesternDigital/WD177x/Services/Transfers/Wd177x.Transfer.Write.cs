using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void RequestWriteData()
    {
        _writeLatchFull = false;
        SetInterrupts(_irq, true);
    }

    private void AdvanceWriteGap()
    {
        _writeGapBytes++;
        if (_writeGapBytes == C.InitialWriteRequestByte) RequestWriteData();
        if (_writeGapBytes == C.InitialWriteDeadlineByte && !_writeLatchFull) { Complete(C.LostData); return; }
        if (_writeGapBytes < (DoubleDensity ? C.MfmWriteGateByte : C.FmWriteGateByte))
        { _timer = ByteClocks; return; }
        _writer.SetGate(true);
        _writeRun = DoubleDensity ? C.MfmLeadBytes : C.FmLeadBytes;
        _phase = Phase.WriteLead;
        QueueWriteWord();
        PublishDriveSignals();
    }

    private byte TakeWriteData()
    {
        if (!_writeLatchFull) { _errors |= C.LostData; return 0; }
        var data = _writeLatch;
        _writeLatchFull = false;
        SetInterrupts(_irq, false);
        return data;
    }

    private byte FormatLookAhead(byte value) => !DoubleDensity ? value : value switch
    {
        C.FormatA1 => C.SyncA1,
        C.FormatC2 => C.SyncC2,
        C.FormatCrc => (byte)(_writer.PredictCrc() >> C.BitsPerByte),
        _ => value
    };

    private void QueueWriteWord()
    {
        switch (_phase)
        {
            case Phase.WriteLead:
                if (_writeRun-- > 0)
                {
                    _writer.TryLoadData(0);
                    _writer.SetLookAhead(_writeRun == 0 && DoubleDensity ? C.SyncA1 : (byte)0);
                    return;
                }
                _phase = Phase.WriteMark;
                _writeRun = DoubleDensity ? C.MfmSyncWords : 0;
                QueueWriteWord();
                break;
            case Phase.WriteMark:
                if (_writeRun-- > 0)
                {
                    _writer.TryLoadFormat(C.FormatA1);
                    _writer.SetLookAhead(C.SyncA1);
                    return;
                }
                var mark = (_command & C.DeletedDataFlag) != 0 ? C.DeletedDataMark : C.DataAddressMark;
                _writer.TryLoadFormat(mark);
                _writer.SetLookAhead(_writeLatchFull ? _writeLatch : (byte)0);
                _phase = Phase.WriteData;
                break;
            case Phase.WriteData:
                if (_remaining-- > 0)
                {
                    _writer.TryLoadData(TakeWriteData());
                    if (_remaining != 0) RequestWriteData();
                    else _writer.SetLookAhead((byte)(_writer.PredictCrc() >> C.BitsPerByte));
                    return;
                }
                _phase = Phase.WriteCrc;
                QueueWriteWord();
                break;
            case Phase.WriteCrc:
                _writer.TryLoadFormat(C.FormatCrc);
                _writer.SetLookAhead(C.FmOrdinaryClock);
                _phase = Phase.WriteTail;
                break;
            case Phase.WriteTail:
                _writer.TryLoadData(C.FmOrdinaryClock);
                _phase = Phase.WriteFinish;
                break;
            case Phase.WriteFinish:
                _timer = CellClocks;
                break;
            case Phase.WriteTrack:
                var value = TakeWriteData();
                _writer.TryLoadFormat(value);
                _formatCrc = value == C.FormatCrc;
                _formatCrcRequested = false;
                if (!_formatCrc) RequestWriteData();
                break;
        }
    }
}
