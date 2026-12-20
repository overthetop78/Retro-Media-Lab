using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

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
        if (_writeGapBytes == Wd177xConstants.InitialWriteRequestByte) RequestWriteData();
        if (_writeGapBytes == Wd177xConstants.InitialWriteDeadlineByte && !_writeLatchFull) { Complete(Wd177xConstants.LostData); return; }
        if (_writeGapBytes < (DoubleDensity ? Wd177xConstants.MfmWriteGateByte : Wd177xConstants.FmWriteGateByte))
        { _timer = ByteClocks; return; }
        _writer.SetGate(true);
        _writeRun = DoubleDensity ? Wd177xConstants.MfmLeadBytes : Wd177xConstants.FmLeadBytes;
        _phase = Phase.WriteLead;
        QueueWriteWord();
        PublishDriveSignals();
    }

    private byte TakeWriteData()
    {
        if (!_writeLatchFull) { _errors |= Wd177xConstants.LostData; return 0; }
        var data = _writeLatch;
        _writeLatchFull = false;
        SetInterrupts(_irq, false);
        return data;
    }

    private byte FormatLookAhead(byte value) => !DoubleDensity ? value : value switch
    {
        Wd177xConstants.FormatA1 => Wd177xConstants.SyncA1,
        Wd177xConstants.FormatC2 => Wd177xConstants.SyncC2,
        Wd177xConstants.FormatCrc => (byte)(_writer.PredictCrc() >> Wd177xConstants.BitsPerByte),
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
                    _writer.SetLookAhead(_writeRun == 0 && DoubleDensity ? Wd177xConstants.SyncA1 : (byte)0);
                    return;
                }
                _phase = Phase.WriteMark;
                _writeRun = DoubleDensity ? Wd177xConstants.MfmSyncWords : 0;
                QueueWriteWord();
                break;
            case Phase.WriteMark:
                if (_writeRun-- > 0)
                {
                    _writer.TryLoadFormat(Wd177xConstants.FormatA1);
                    _writer.SetLookAhead(Wd177xConstants.SyncA1);
                    return;
                }
                var mark = (_command & Wd177xConstants.DeletedDataFlag) != 0 ? Wd177xConstants.DeletedDataMark : Wd177xConstants.DataAddressMark;
                _writer.TryLoadFormat(mark);
                _writer.SetLookAhead(_writeLatchFull ? _writeLatch : (byte)0);
                _phase = Phase.WriteData;
                break;
            case Phase.WriteData:
                if (_remaining-- > 0)
                {
                    _writer.TryLoadData(TakeWriteData());
                    if (_remaining != 0) RequestWriteData();
                    else _writer.SetLookAhead((byte)(_writer.PredictCrc() >> Wd177xConstants.BitsPerByte));
                    return;
                }
                _phase = Phase.WriteCrc;
                QueueWriteWord();
                break;
            case Phase.WriteCrc:
                _writer.TryLoadFormat(Wd177xConstants.FormatCrc);
                _writer.SetLookAhead(Wd177xConstants.FmOrdinaryClock);
                _phase = Phase.WriteTail;
                break;
            case Phase.WriteTail:
                _writer.TryLoadData(Wd177xConstants.FmOrdinaryClock);
                _phase = Phase.WriteFinish;
                break;
            case Phase.WriteFinish:
                _timer = CellClocks;
                break;
            case Phase.WriteTrack:
                var value = TakeWriteData();
                _writer.TryLoadFormat(value);
                _formatCrc = value == Wd177xConstants.FormatCrc;
                _formatCrcRequested = false;
                if (!_formatCrc) RequestWriteData();
                break;
        }
    }
}
