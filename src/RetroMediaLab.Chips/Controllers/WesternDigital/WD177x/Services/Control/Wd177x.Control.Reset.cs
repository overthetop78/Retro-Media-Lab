using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public void Reset()
    {
        _command = _track = _data = _errors = 0;
        _sector = Wd177xConstants.InitialSector;
        _phase = Phase.Idle;
        _timer = 0;
        _forceIndex = _forceImmediate = _step = _direction = false;
        _motor = _spinComplete = _verify = _writeLatchFull = false;
        _typeOne = true;
        _motorIndexes = _idleIndexes = _spinIndexes = _searchIndexes = 0;
        _reader.Reset();
        _writer.Reset();
        ResetBus();
        SetInterrupts(false, false);
        PublishDriveSignals();
    }
}
