using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public void WriteCommand(byte value)
    {
        if (_testMode || _phase == Phase.Resetting) return;
        if ((value & Hd63463Constants.AbortMask) == (byte)Command.Abort)
        {
            BeginAbort();
            return;
        }
        if (_polling && value == (byte)Command.DisablePolling)
        {
            DisablePolling();
            return;
        }
        if (Busy) return;
        if (value == (byte)Command.Recall)
        {
            BeginControl(Phase.Recalling, Hd63463Constants.RecallCycles);
            return;
        }
        var length = _parameterWrite;
        _parameterRead = _parameterWrite = 0;
        _command = (Command)value;
        _status = Hd63463Constants.ParameterReject;
        _phase = Phase.Executing;
        SetDrq(false);
        UpdateInterrupt();
        ExecuteCommand(length);
    }
}
