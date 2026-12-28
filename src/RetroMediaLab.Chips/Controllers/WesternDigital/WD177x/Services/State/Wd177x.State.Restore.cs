using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public bool CanRestoreState(Wd177xState state)
    {
        try { ValidateState(state); return true; }
        catch (ArgumentException) { return false; }
    }

    private void ValidateState(Wd177xState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.FormatVersion != Wd177xConstants.StateFormatVersion
            || state.Model != _model
            || state.Clock != _clock
            || state.Reader is null
            || state.Writer is null
            || state.Id?.Length != _id.Length
            || !Enum.IsDefined(state.Phase)
            || state.BusRegister < 0
            || state.BusRegister > Wd177xConstants.RegisterMask
            || state.Timer < 0
            || state.IdOffset < 0
            || state.IdOffset > Wd177xConstants.IdBytes + Wd177xConstants.CrcBytes
            || state.Remaining < -1
            || state.Remaining >
                (Wd177xConstants.SectorSizeBase << Wd177xConstants.SectorSizeMask)
            || state.SearchBytes < 0
            || state.SearchBytes > Wd177xConstants.MfmDataSearchBytes
            || state.WriteGapBytes < 0
            || state.WriteGapBytes > Wd177xConstants.MfmWriteGateByte)
        {
            throw new ArgumentException(null, nameof(state));
        }

        var reader = state.Reader;
        var writer = state.Writer;

        if (reader.DoubleDensity != writer.DoubleDensity
            || reader.WordBits < 0
            || reader.WordBits >= Wd177xConstants.CellsPerWord
            || reader.SampleCountdown < 0
            || reader.SampleCountdown > Wd177xConstants.FmCellClocks
            || (reader.Sampling && reader.SampleCountdown == 0)
            || reader.A1Run < 0
            || reader.A1Run > Wd177xConstants.MfmSyncWords
            || reader.C2Run < 0
            || reader.C2Run > Wd177xConstants.MfmSyncWords
            || reader.Shift != unchecked((ushort)reader.History))
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (writer.RemainingCells < 0
            || writer.RemainingCells > Wd177xConstants.CellsPerWord * Wd177xConstants.CrcBytes
            || writer.DataHistory < 0
            || writer.DataHistory > Wd177xConstants.PreviousDataMask
            || (!writer.Gate
                && (writer.RemainingCells != 0
                    || writer.WriteData
                    || writer.RisingEdge != 0
                    || writer.FallingEdge != 0))
            || (writer.Gate
                && (state.WriteProtected
                    || state.Reset
                    || state.Phase is not (
                        Phase.WriteGap
                        or Phase.WriteLead
                        or Phase.WriteMark
                        or Phase.WriteData
                        or Phase.WriteCrc
                        or Phase.WriteTail
                        or Phase.WriteFinish
                        or Phase.WriteTrack))))
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (state.Phase == Phase.ReadId
            && state.IdOffset >= Wd177xConstants.IdBytes + Wd177xConstants.CrcBytes)
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (state.Phase == Phase.ReadData
            && state.Remaining <= 0)
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (state.Phase == Phase.ReadDataCrc
            && (state.Remaining <= 0
                || state.Remaining > Wd177xConstants.CrcBytes))
        {
            throw new ArgumentException(null, nameof(state));
        }
    }

    public void RestoreState(Wd177xState state)
    {
        ValidateState(state);

        _reader.RestoreState(state.Reader);
        _writer.RestoreState(state.Writer);

        state.Id.CopyTo(_id, 0);

        BusData = state.BusData;
        StepPulses = state.StepPulses;
        DataBytesRead = state.DataBytesRead;
        DataBytesWritten = state.DataBytesWritten;

        var outputs = state.PublishedDriveOutputs;

        _publishedDriveOutputs = new(
            outputs.Motor,
            outputs.Step,
            outputs.Direction,
            outputs.WriteGate,
            outputs.Active,
            outputs.Reading,
            outputs.Writing,
            outputs.DoubleDensity);

        _busSelected = state.BusSelected;
        _busRead = state.BusRead;
        _busRegister = state.BusRegister;
        _busWriteData = state.BusWriteData;

        _command = state.Command;
        _track = state.Track;
        _sector = state.Sector;
        _data = state.Data;
        _errors = state.Errors;
        _seekTarget = state.SeekTarget;
        _writeLatch = state.WriteLatch;

        _drq = state.Drq;
        _irq = state.Irq;
        _typeOne = state.TypeOne;
        _forceIndex = state.ForceIndex;
        _forceImmediate = state.ForceImmediate;

        _index = state.Index;
        _trackZero = state.TrackZero;
        _writeProtected = state.WriteProtected;
        _readData = state.ReadData;
        _reset = state.Reset;

        _motor = state.Motor;
        _spinComplete = state.SpinComplete;
        _step = state.Step;
        _direction = state.Direction;
        _verify = state.Verify;

        _writeLatchFull = state.WriteLatchFull;
        _formatCrc = state.FormatCrc;
        _formatCrcRequested = state.FormatCrcRequested;

        _timer = state.Timer;
        _motorIndexes = state.MotorIndexes;
        _idleIndexes = state.IdleIndexes;
        _spinIndexes = state.SpinIndexes;
        _searchIndexes = state.SearchIndexes;
        _restoreSteps = state.RestoreSteps;

        _idOffset = state.IdOffset;
        _remaining = state.Remaining;
        _searchBytes = state.SearchBytes;
        _writeRun = state.WriteRun;
        _writeGapBytes = state.WriteGapBytes;

        _crc = state.Crc;
        _phase = state.Phase;
    }
}
