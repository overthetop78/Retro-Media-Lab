using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void TimerFinished()
    {
        switch (_phase)
        {
            case Phase.DirectionSetup: EmitStep(); break;
            case Phase.StepPulse:
                _step = false;
                PublishDriveSignals();
                _phase = Phase.StepDelay;
                _timer = Math.Max(1, Milliseconds(_stepMilliseconds[_command & C.StepRateMask])
                    - (DoubleDensity ? C.MfmStepPulseClocks : C.FmStepPulseClocks));
                break;
            case Phase.StepDelay: AfterStepDelay(); break;
            case Phase.Settle: if (_verify) StartSearch(); else BeginDataCommand(); break;
            case Phase.AddressTail:
                if (_drq) _errors |= C.LostData;
                Complete();
                break;
            case Phase.WriteTrackPrime:
                if (!_writeLatchFull) Complete(C.LostData);
                else _phase = Phase.WaitWriteTrack;
                break;
            case Phase.WriteGap: AdvanceWriteGap(); break;
            case Phase.WriteFinish: FinishSector(); break;
        }
    }
}
