using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _writeRun;
    private ushort _writeWord;
    private int _writeCrc;
    private int _writeFieldOffset;

    private bool QueueWriteWord(byte value, byte clocks = C.NormalClocks)
    {
        _writeWord = EncodeFmWord(value, clocks);
        return true;
    }

    private bool QueueCrcData(byte value)
    {
        _writeCrc = CrcByte(_writeCrc, value);
        return QueueWriteWord(value);
    }

    private void NextWriteRun(WritePhase phase, int count)
    {
        _writePhase = phase;
        _writeRun = count;
    }

    private bool LoadSerialWriteWord()
    {
        while (_serialPhase == SerialPhase.Writing)
        {
            switch (_writePhase)
            {
                case WritePhase.Gap5:
                    if (_writeRun-- > 0) return QueueWriteWord(C.GapFill);
                    NextWriteRun(WritePhase.IndexSync, C.FmSyncBytes);
                    break;
                case WritePhase.IndexSync:
                    if (_writeRun-- > 0) return QueueWriteWord(0);
                    _writePhase = WritePhase.IndexMark;
                    break;
                case WritePhase.IndexMark:
                    NextWriteRun(WritePhase.Gap1, _parameters[4]);
                    return QueueWriteWord(C.IndexAddressMark, C.IndexMarkClocks);
                case WritePhase.Gap1:
                case WritePhase.Gap3:
                    if (_writeRun-- > 0) return QueueWriteWord(C.GapFill);
                    NextWriteRun(WritePhase.IdSync, C.FmSyncBytes);
                    break;
                case WritePhase.IdSync:
                    if (_writeRun-- > 0) return QueueWriteWord(0);
                    _writePhase = WritePhase.IdMark;
                    break;
                case WritePhase.IdMark:
                    _writeCrc = CrcByte(C.CrcInitial, C.IdAddressMark);
                    _writeFieldOffset = 0;
                    _writePhase = WritePhase.Header;
                    if (!RequestSerialWrite()) return false;
                    return QueueWriteWord(C.IdAddressMark, C.AddressMarkClocks);
                case WritePhase.Header:
                    if (!ConsumeSerialWrite(out var header)) return false;
                    if (++_writeFieldOffset == C.FormatIdSize) _writePhase = WritePhase.HeaderCrcHigh;
                    else if (!RequestSerialWrite()) return false;
                    return QueueCrcData(header);
                case WritePhase.HeaderCrcHigh:
                    _writePhase = WritePhase.HeaderCrcLow;
                    return QueueWriteWord((byte)(_writeCrc >> C.BitsPerByte));
                case WritePhase.HeaderCrcLow:
                    NextWriteRun(WritePhase.Gap2, C.Gap2Bytes);
                    return QueueWriteWord((byte)_writeCrc);
                case WritePhase.Gap2:
                    if (_writeRun-- > 0) return QueueWriteWord(C.GapFill);
                    NextWriteRun(WritePhase.DataSync, C.FmSyncBytes);
                    break;
                case WritePhase.DataSync:
                    if (_writeRun-- > 0) return QueueWriteWord(0);
                    _writePhase = WritePhase.DataMark;
                    break;
                case WritePhase.DataMark:
                    var mark = _command is C.WriteDeletedSingle or C.WriteDeletedMultiple ? C.DeletedDataMark : C.NormalDataMark;
                    _writeCrc = CrcByte(C.CrcInitial, mark);
                    _writeFieldOffset = 0;
                    _writePhase = WritePhase.Payload;
                    if (_command != C.Format && !RequestSerialWrite()) return false;
                    return QueueWriteWord(mark, C.AddressMarkClocks);
                case WritePhase.Payload:
                    var data = C.FormatFill;
                    if (_command != C.Format && !ConsumeSerialWrite(out data)) return false;
                    if (++_writeFieldOffset == _sectorSize) _writePhase = WritePhase.DataCrcHigh;
                    else if (_command != C.Format && !RequestSerialWrite()) return false;
                    return QueueCrcData(data);
                case WritePhase.DataCrcHigh:
                    _writePhase = WritePhase.DataCrcLow;
                    return QueueWriteWord((byte)(_writeCrc >> C.BitsPerByte));
                case WritePhase.DataCrcLow:
                    if (_command == C.Format)
                    {
                        if (--_remaining == 0) _writePhase = WritePhase.Gap4Start;
                        else NextWriteRun(WritePhase.Gap3, _parameters[1]);
                    }
                    else _writePhase = WritePhase.Postamble;
                    return QueueWriteWord((byte)_writeCrc);
                case WritePhase.Postamble:
                    _writePhase = WritePhase.FinishSector;
                    return QueueWriteWord(C.GapFill);
                case WritePhase.FinishSector:
                    FinishSerialWrite();
                    return false;
                case WritePhase.Gap4Start:
                    _writePhase = WritePhase.Gap4;
                    return QueueWriteWord(C.GapFill);
                case WritePhase.Gap4:
                    return QueueWriteWord(C.GapFill);
                default:
                    return false;
            }
        }
        return false;
    }
}
