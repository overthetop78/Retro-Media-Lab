using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool CompleteControlEvent()
    {
        switch (_phase)
        {
            case Phase.Resetting:
            case Phase.Recalling:
                _status = 0;
                _phase = Phase.Idle;
                UpdateInterrupt();
                return true;
            case Phase.Specifying:
                CompleteSpecify();
                return true;
            case Phase.AbortingOutputs:
                _selected = false;
                _activity = 0;
                _phase = Phase.Aborting;
                // Subtract rounded absolute deadlines, so a non-integral host
                // clock does not lengthen the complete command by one tick.
                _delay = ControllerCycles(Hd63463Constants.AbortCycles) - ControllerCycles(Hd63463Constants.AbortOutputsCycles);
                if (_delay == 0) Finish(Hd63463Constants.AbortAccepted);
                return true;
            case Phase.Aborting:
                Finish(Hd63463Constants.AbortAccepted);
                return true;
            default:
                return false;
        }
    }
}
