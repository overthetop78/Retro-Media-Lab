using System.IO;
using System.Text.Json;
using Hd63463ContextConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ContextConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public byte[] SaveContext()
    {
        if (_selectedImage is not null && !ReferenceEquals(_selectedImage, _disk(_unit)))
            throw new InvalidDataException();
        for (int i = 0; i < _seekImages.Length; i++)
            if (_seekImages[i] is not null && !ReferenceEquals(_seekImages[i], _disk(i)))
                throw new InvalidDataException();
        return JsonSerializer.SerializeToUtf8Bytes(new ContextState
        {
            Signature = Hd63463ContextConstants.Signature,
            Version = Hd63463ContextConstants.Version,
            Head = _head,
            Sector = _sector,
            TestMode = _testMode,
            Drq = _drq,
            Cylinders = _cylinders,
            Heads = _heads,
            Sectors = _sectors,
            RecordLengths = _recordLengths,
            Specified = _specified,
            Latencies = _latencies,
            WriteLatencies = _writeLatencies,
            Speeds = _speeds,
            RotationsPerMinute = _rotationsPerMinute,
            Unit = _unit,
            Selected = _selected,
            Seeks = _seeks,
            Reads = _reads,
            Writes = _writes,
            Activity = _activity,
            FormatDmaBytes = _formatDmaBytes,
            FormatRecordCount = _formatRecordCount,
            Clock = _clock,
            Status = _status,
            Command = _command,
            Phase = _phase,
            Initialized = _initialized,
            IdentifierTrackSectors = _identifierTrackSectors?.ToArray(),
            IdentifierIndex = _identifierIndex,
            IdentifierDmaBytes = _identifierDmaBytes,
            IdentifierSectors = _identifierSectors,
            Irq = _irq,
            InterruptMode = _interruptMode,
            Parameters = _parameters,
            ParameterRead = _parameterRead,
            ParameterWrite = _parameterWrite,
            Polling = _polling,
            ReadyBuffers = _readyBuffers,
            RecordOffset = _recordOffset,
            DiskBuffer = _diskBuffer,
            HostChunksRemaining = _hostChunksRemaining,
            RecordComplete = _recordComplete,
            RecordDmaDone = _recordDmaDone,
            BetweenRecords = _betweenRecords,
            WriteReady = _writeReady,
            WaitingForReadBuffer = _waitingForReadBuffer,
            RecordStage = _recordStage,
            RotationPositions = _rotationPositions,
            RotationRates = _rotationRates,
            RecordTrackSectors = _recordTrackSectors?.ToArray(),
            PhysicalRecord = _physicalRecord,
            SearchTimeout = _searchTimeout,
            TimeoutClockPhase = _timeoutClockPhase,
            SeekDelays = _seekDelays,
            ValidUnits = _validUnits,
            CompletedSeeks = _completedSeeks,
            Tracks = _tracks,
            Cylinder = _cylinder,
            Specification = _specification,
            Delay = _delay,
            Remaining = _remaining,
            WriteSectorBuffer = _writeSectorBuffer,
            Buffers = _buffers,
            Buffer = _buffer,
            BufferOffset = _bufferOffset,
            LastEccSyndrome = _lastEccSyndrome,
            LastEccLength = _lastEccLength,
            LastEccAvailable = _lastEccAvailable,
            ReadFieldStatus = _readFieldStatus,
            SelectedImagePresent = _selectedImage is not null,
            SeekImagePresent = _seekImages.Select(image => image is not null).ToArray(),
        });
    }

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidDataException or OverflowException)
        { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Signature != Hd63463ContextConstants.Signature || s.Version != Hd63463ContextConstants.Version ||
            s.Cylinders is null || s.Cylinders.Length != _cylinders.Length ||
            s.Heads is null || s.Heads.Length != _heads.Length ||
            s.Sectors is null || s.Sectors.Length != _sectors.Length ||
            s.RecordLengths is null || s.RecordLengths.Length != _recordLengths.Length ||
            s.Specified is null || s.Specified.Length != _specified.Length ||
            s.Latencies is null || s.Latencies.Length != _latencies.Length ||
            s.WriteLatencies is null || s.WriteLatencies.Length != _writeLatencies.Length ||
            s.Speeds is null || s.Speeds.Length != _speeds.Length ||
            s.RotationsPerMinute is null || s.RotationsPerMinute.Length != _rotationsPerMinute.Length ||
            s.Seeks is null || s.Seeks.Length != _seeks.Length ||
            s.Reads is null || s.Reads.Length != _reads.Length ||
            s.Writes is null || s.Writes.Length != _writes.Length ||
            s.Clock != _clock ||
            s.Parameters is null || s.Parameters.Length != _parameters.Length ||
            s.ReadyBuffers is null || s.ReadyBuffers.Length != _readyBuffers.Length ||
            s.RotationPositions is null || s.RotationPositions.Length != _rotationPositions.Length ||
            s.RotationRates is null || s.RotationRates.Length != _rotationRates.Length ||
            s.SeekDelays is null || s.SeekDelays.Length != _seekDelays.Length ||
            s.Tracks is null || s.Tracks.Length != _tracks.Length ||
            s.Specification is null || s.Specification.Length != _specification.Length ||
            s.WriteSectorBuffer is null ||
            s.Buffers is null || s.Buffers.Length != _buffers.Length ||
            !Enum.IsDefined(s.Phase) ||
            !Enum.IsDefined(s.RecordStage) ||
            (uint)s.Unit >= _seekImages.Length ||
            s.SeekImagePresent is null || s.SeekImagePresent.Length != _seekImages.Length ||
            s.SelectedImagePresent && _disk(s.Unit) is null ||
            s.Buffers.Any(buffer => buffer is null || buffer.Length != _buffers[0].Length) ||
            (uint)s.Buffer >= _buffers.Length ||
            (uint)s.DiskBuffer >= _buffers.Length ||
            s.BufferOffset < 0 || s.BufferOffset > _buffers[0].Length ||
            s.ParameterRead < 0 || s.ParameterRead > _parameters.Length ||
            s.ParameterWrite < 0 || s.ParameterWrite > _parameters.Length ||
            s.Delay < 0 ||
            s.Cylinder < 0 ||
            s.Head < 0 ||
            s.Sector < 0 ||
            s.Tracks.Any(track => track < 0))
            throw new InvalidDataException();
        for (int i = 0; i < _seekImages.Length; i++)
            if (s.SeekImagePresent[i] && _disk(i) is null) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _head = s.Head;
        _sector = s.Sector;
        _testMode = s.TestMode;
        _drq = s.Drq;
        s.Cylinders.CopyTo(_cylinders, 0);
        s.Heads.CopyTo(_heads, 0);
        s.Sectors.CopyTo(_sectors, 0);
        s.RecordLengths.CopyTo(_recordLengths, 0);
        s.Specified.CopyTo(_specified, 0);
        s.Latencies.CopyTo(_latencies, 0);
        s.WriteLatencies.CopyTo(_writeLatencies, 0);
        s.Speeds.CopyTo(_speeds, 0);
        s.RotationsPerMinute.CopyTo(_rotationsPerMinute, 0);
        _unit = s.Unit;
        _selected = s.Selected;
        s.Seeks.CopyTo(_seeks, 0);
        s.Reads.CopyTo(_reads, 0);
        s.Writes.CopyTo(_writes, 0);
        _activity = s.Activity;
        _formatDmaBytes = s.FormatDmaBytes;
        _formatRecordCount = s.FormatRecordCount;
        _status = s.Status;
        _command = s.Command;
        _phase = s.Phase;
        _initialized = s.Initialized;
        _identifierTrackSectors = s.IdentifierTrackSectors;
        _identifierIndex = s.IdentifierIndex;
        _identifierDmaBytes = s.IdentifierDmaBytes;
        _identifierSectors = s.IdentifierSectors;
        _irq = s.Irq;
        _interruptMode = s.InterruptMode;
        s.Parameters.CopyTo(_parameters, 0);
        _parameterRead = s.ParameterRead;
        _parameterWrite = s.ParameterWrite;
        _polling = s.Polling;
        s.ReadyBuffers.CopyTo(_readyBuffers, 0);
        _recordOffset = s.RecordOffset;
        _diskBuffer = s.DiskBuffer;
        _hostChunksRemaining = s.HostChunksRemaining;
        _recordComplete = s.RecordComplete;
        _recordDmaDone = s.RecordDmaDone;
        _betweenRecords = s.BetweenRecords;
        _writeReady = s.WriteReady;
        _waitingForReadBuffer = s.WaitingForReadBuffer;
        _recordStage = s.RecordStage;
        s.RotationPositions.CopyTo(_rotationPositions, 0);
        s.RotationRates.CopyTo(_rotationRates, 0);
        _recordTrackSectors = s.RecordTrackSectors;
        _physicalRecord = s.PhysicalRecord;
        _searchTimeout = s.SearchTimeout;
        _timeoutClockPhase = s.TimeoutClockPhase;
        s.SeekDelays.CopyTo(_seekDelays, 0);
        _validUnits = s.ValidUnits;
        _completedSeeks = s.CompletedSeeks;
        s.Tracks.CopyTo(_tracks, 0);
        _cylinder = s.Cylinder;
        s.Specification.CopyTo(_specification, 0);
        _delay = s.Delay;
        _remaining = s.Remaining;
        _writeSectorBuffer = s.WriteSectorBuffer;
        for (int i = 0; i < _buffers.Length; i++) s.Buffers[i].CopyTo(_buffers[i], 0);
        _buffer = s.Buffer;
        _bufferOffset = s.BufferOffset;
        _lastEccSyndrome = s.LastEccSyndrome;
        _lastEccLength = s.LastEccLength;
        _lastEccAvailable = s.LastEccAvailable;
        _readFieldStatus = s.ReadFieldStatus;
        _selectedImage = s.SelectedImagePresent ? _disk(s.Unit) : null;
        for (int i = 0; i < _seekImages.Length; i++) _seekImages[i] = s.SeekImagePresent[i] ? _disk(i) : null;
        // Restore levels without synthesizing edges on connected devices.
    }
}
