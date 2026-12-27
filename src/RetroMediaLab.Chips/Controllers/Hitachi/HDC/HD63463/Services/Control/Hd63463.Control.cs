using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool _testMode;

    private void BeginControl(Phase phase, int cycles)
    {
        _phase = phase;
        _status = Hd63463Constants.ParameterReject | Hd63463Constants.Busy;
        _parameterRead = _parameterWrite = 0;
        _delay = ControllerCycles(cycles);
        SetDrq(false);
        UpdateInterrupt();
    }

    private void BeginAbort()
    {
        _command = Command.Abort;
        _polling = false;
        Array.Clear(_seekDelays);
        Array.Clear(_seekImages);
        _completedSeeks = 0;
        ResetRecord();
        ResetErrorCode();
        BeginControl(Phase.AbortingOutputs, Hd63463Constants.AbortOutputsCycles);
    }

    public bool DriveOutputsEnabled => !_testMode;
}
