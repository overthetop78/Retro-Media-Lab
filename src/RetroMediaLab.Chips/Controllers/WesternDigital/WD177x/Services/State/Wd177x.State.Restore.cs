using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public void RestoreState(Wd177xState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.FormatVersion != C.StateFormatVersion || state.Model != _model || state.Clock != _clock
            || state.Reader is null || state.Writer is null || state.Id?.Length != _id.Length || !Enum.IsDefined(state.Phase))
            throw new ArgumentException(nameof(state));
        _reader.RestoreState(state.Reader);
        _writer.RestoreState(state.Writer);
        state.Id.CopyTo(_id, 0);
        BusData = state.BusData;
        StepPulses = state.StepPulses;
        DataBytesRead = state.DataBytesRead;
        DataBytesWritten = state.DataBytesWritten;
        var outputs = state.PublishedDriveOutputs;
        _publishedDriveOutputs = new(outputs.Motor, outputs.Step, outputs.Direction, outputs.WriteGate,
            outputs.Active, outputs.Reading, outputs.Writing, outputs.DoubleDensity);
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
