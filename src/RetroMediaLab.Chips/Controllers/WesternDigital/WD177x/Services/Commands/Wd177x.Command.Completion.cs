using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void Complete(byte errors = 0)
    {
        _errors |= errors;
        _phase = Phase.Idle;
        _timer = 0;
        _step = false;
        _idleIndexes = 0;
        _writer.SetGate(false);
        SetInterrupts(true, false);
        PublishDriveSignals();
    }
}
