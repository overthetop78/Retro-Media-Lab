using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Stage = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463RecordStage;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

/// <summary>Le champ DATA traverse deux RAM de 256 octets, indépendamment de sa longueur RL.</summary>
public sealed partial class Hd63463
{
    private readonly bool[] _readyBuffers = new bool[Hd63463Constants.BufferCount];

    private int _recordOffset;

    private int _diskBuffer;

    private int _hostChunksRemaining;

    private bool _recordComplete;

    private bool _recordDmaDone;

    private bool _betweenRecords;

    private bool _writeReady;

    private bool _waitingForReadBuffer;

    private Stage _recordStage;

    private int RecordBytes => _recordLengths[_unit];

    private bool HasBufferedData => _readyBuffers[0] || _readyBuffers[1];

    private void ResetRecord()
    {
        _recordTrackSectors = null;
        _identifierTrackSectors = null;
        _physicalRecord = 0;
        _recordOffset = _hostChunksRemaining = 0;
        _diskBuffer = _buffer;
        _recordComplete = _recordDmaDone = _betweenRecords = _writeReady = _waitingForReadBuffer = false;
        _recordStage = Stage.Idle;
        _searchTimeout = 0;
        _readFieldStatus = 0;
        Array.Clear(_readyBuffers);
    }

    private void BeginRecordCommand()
    {
        _recordStage = Stage.Preparing;
        _status |= Hd63463Constants.Busy;
        _activity = Math.Max(1, _clock / Hd63463Constants.MillisecondsPerSecond * Hd63463Constants.ActivityMilliseconds);
        var latency = Writing ? _writeLatencies[_unit] : _latencies[_unit];
        _delay = Delay(latency * Hd63463Constants.MillisecondsPerSecond);
        UpdateInterrupt();
    }
}
