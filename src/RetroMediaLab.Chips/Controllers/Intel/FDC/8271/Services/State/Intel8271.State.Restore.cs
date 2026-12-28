using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    /// <summary>Réinjecte l'état sans horloge, notification ni accès à un lecteur.</summary>
    public bool CanRestoreState(Intel8271State state)
    {
        try { ValidateRestoreState(state); return true; }
        catch (ArgumentException) { return false; }
    }

    private void ValidateRestoreState(Intel8271State state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.FormatVersion != Intel8271Constants.StateFormatVersion || state.InputClock != _clock || state.ChipClock != _chipClock
            || state.Buffer is null || !Enum.IsDefined(state.Phase) || !Enum.IsDefined(state.SerialPhase) || !Enum.IsDefined(state.WritePhase)
            || state.Special?.Length != _special.Length
            || state.Parameters?.Length != _parameters.Length
            || state.Tracks?.Length != _tracks.Length
            || state.SeekSteps?.Length != _seekSteps.Length
            || state.ReadBytes?.Length != _readBytes.Length
            || state.WrittenBytes?.Length != _writtenBytes.Length
            || state.ReadyInputs?.Length != _readyInputs.Length
            || state.ProtectInputs?.Length != _protectInputs.Length
            || state.TrackZeroInputs?.Length != _trackZeroInputs.Length
            || state.IndexInputs?.Length != _indexInputs.Length
            || state.FaultInputs?.Length != _faultInputs.Length
            || state.NotReadyLatched?.Length != _notReadyLatched.Length
            || state.PhysicalTracks?.Length != _physicalTracks.Length
            || state.SerialHeader?.Length != _serialHeader.Length
            ) throw new ArgumentException(nameof(state));
        ValidateStateValues(state);
    }

    public void RestoreState(Intel8271State state)
    {
        ValidateRestoreState(state);
        unchecked { _sequencerGeneration++; }
        BusData = state.BusData;
        _buffer = (byte[])state.Buffer.Clone();
        state.Special.CopyTo(_special, 0);
        state.Parameters.CopyTo(_parameters, 0);
        state.Tracks.CopyTo(_tracks, 0);
        state.SeekSteps.CopyTo(_seekSteps, 0);
        state.ReadBytes.CopyTo(_readBytes, 0);
        state.WrittenBytes.CopyTo(_writtenBytes, 0);
        state.ReadyInputs.CopyTo(_readyInputs, 0);
        state.ProtectInputs.CopyTo(_protectInputs, 0);
        state.TrackZeroInputs.CopyTo(_trackZeroInputs, 0);
        state.IndexInputs.CopyTo(_indexInputs, 0);
        state.FaultInputs.CopyTo(_faultInputs, 0);
        state.NotReadyLatched.CopyTo(_notReadyLatched, 0);
        state.PhysicalTracks.CopyTo(_physicalTracks, 0);
        state.SerialHeader.CopyTo(_serialHeader, 0);
        _commandPending = state.CommandPending;
        _parameterPending = state.ParameterPending;
        _bufferedCommand = state.BufferedCommand;
        _bufferedParameter = state.BufferedParameter;
        _registerClockFraction = state.RegisterClockFraction / _clockGcd;
        _busReading = state.BusReading;
        _busWriting = state.BusWriting;
        _busSelected = state.BusSelected;
        _busDack = state.BusDack;
        _busRegister = state.BusRegister;
        _busWriteValue = state.BusWriteValue;
        _inputClockCount = state.InputClockCount;
        _publishedClockEvent = state.PublishedClockEvent;
        _unloadCount = state.UnloadCount;
        _resetAsserted = state.ResetAsserted;
        _dataRequest = state.DataRequest;
        _status = state.Status;
        _result = state.Result;
        _data = state.Data;
        _command = state.Command;
        _driveOutput = state.DriveOutput;
        _mode = state.Mode;
        _parameterCount = state.ParameterCount;
        _requiredParameters = state.RequiredParameters;
        _drive = state.Drive;
        _sector = state.Sector;
        _remaining = state.Remaining;
        _sectorSize = state.SectorSize;
        _offset = state.Offset;
        _delay = state.Delay;
        _stepTicks = state.StepTicks;
        _settleTicks = state.SettleTicks;
        _loadTicks = state.LoadTicks;
        _awaitingData = state.AwaitingData;
        _deletedResult = state.DeletedResult;
        _phase = state.Phase;
        _mechanicalSpeedPercent = state.MechanicalSpeedPercent;
        _externalCount = state.ExternalCount;
        _recalibrating = state.Recalibrating;
        _didStep = state.DidStep;
        _seekRemaining = state.SeekRemaining;
        _seekTarget = state.SeekTarget;
        _seekDirection = state.SeekDirection;
        _scanMatches = state.ScanMatches;
        _scanEqual = state.ScanEqual;
        _scanFieldOffset = state.ScanFieldOffset;
        _scanResult = state.ScanResult;
        _serialPhase = state.SerialPhase;
        _readDataLevel = state.ReadDataLevel;
        _clockWindow = state.ClockWindow;
        _phaseLockedSeparator = state.PhaseLockedSeparator;
        _previousPulseWasClock = state.PreviousPulseWasClock;
        _readPulseSeen = state.ReadPulseSeen;
        _separatorSynchronized = state.SeparatorSynchronized;
        _ploClockLevel = state.PloClockLevel;
        _readPulseGap = state.ReadPulseGap / _clockGcd;
        _readFullCellRun = state.ReadFullCellRun;
        _clockPulse = state.ClockPulse;
        _dataPulse = state.DataPulse;
        _serialClockStarted = state.SerialClockStarted;
        _serialFraction = state.SerialFraction / _clockGcd;
        _serialDataShift = state.SerialDataShift;
        _serialClockShift = state.SerialClockShift;
        _serialBits = state.SerialBits;
        _serialZeroBits = state.SerialZeroBits;
        _serialSyncArmed = state.SerialSyncArmed;
        _inSync = state.InSync;
        _serialFieldOffset = state.SerialFieldOffset;
        _serialCrc = state.SerialCrc;
        _serialPayloadOffset = state.SerialPayloadOffset;
        _serialSkipData = state.SerialSkipData;
        _serialIndexCount = state.SerialIndexCount;
        _serialRequestTicks = state.SerialRequestTicks;
        _seekRetryCount = state.SeekRetryCount;
        _writePhase = state.WritePhase;
        _writeGapBits = state.WriteGapBits;
        _writeRun = state.WriteRun;
        _writeWord = state.WriteWord;
        _writeHalfBit = state.WriteHalfBit;
        _writeHalfDelay = state.WriteHalfDelay;
        _writeFraction = state.WriteFraction / _clockGcd;
        _writeCrc = state.WriteCrc;
        _writeFieldOffset = state.WriteFieldOffset;
        _writeLatch = state.WriteLatch;
        _writeLatchFull = state.WriteLatchFull;
        _writeData = state.WriteData;
        _writePulseAge = state.WritePulseAge;
        _writeStopping = state.WriteStopping;
        _writeFinishRequested = state.WriteFinishRequested;
        _writeFinishingFormat = state.WriteFinishingFormat;
    }
}
