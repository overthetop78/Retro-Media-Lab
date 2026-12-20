using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void BeginAbort()
    {
        _command = Command.Abort;
        _polling = false;
        Array.Clear(_seekDelays);
        _completedSeeks = 0;
        ResetRecord();
        ResetErrorCode();
        BeginControl(Phase.AbortingOutputs, Hd63463Constants.AbortOutputsCycles);
    }
}
