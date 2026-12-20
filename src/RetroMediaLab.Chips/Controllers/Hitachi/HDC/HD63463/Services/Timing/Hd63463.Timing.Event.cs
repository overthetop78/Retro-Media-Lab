using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void ExecuteEvent()
    {
        if (CompleteControlEvent()) return;
        if (_phase == Phase.WaitingIdentifierIndex)
        {
            _phase = Phase.ReadingIdentifiers;
            ScheduleIdentifier();
            return;
        }
        if (_phase == Phase.WaitingFormatIndex)
        {
            _phase = Phase.Formatting;
            ScheduleDataFragment();
            return;
        }
        if (_phase == Phase.FinishingFormatTrack) { Finish(); return; }
        if (_phase == Phase.EnteringTest)
        {
            _testMode = true;
            _selected = _polling = false;
            _activity = 0;
            _phase = Phase.Idle;
            _status = Hd63463Constants.ParameterReject;
            SetDrq(false);
            UpdateInterrupt();
            return;
        }
        if (_phase == Phase.OpeningBuffer) { OpenBuffer(); return; }
        if (_phase == Phase.Positioning) { FinishPositioning(); return; }
        if (_remaining == 0) { Finish(); return; }
        if (!CheckAddress(requireIdentifier: _phase is not (Phase.Reading or Phase.Checking or Phase.Writing or Phase.Comparing))) return;
        try
        {
            if (_phase == Phase.ReadingIdentifiers) { CollectIdentifier(); return; }
            switch (_phase)
            {
                case Phase.Reading:
                case Phase.Checking:
                    if (AdvanceRecordStage()) ReadRecordFragment();
                    break;
                case Phase.Writing:
                case Phase.Comparing:
                    if (AdvanceRecordStage()) WriteRecordEvent();
                    break;
                case Phase.ReceivingFormatIdentifiers:
                    if (DmaMode) SetDrq(true);
                    else BeginFormatTrack();
                    break;
                case Phase.Formatting:
                    WriteFormatFragment();
                    break;
            }
        }
        catch (Exception error) when (MediaFailure(error))
        {
            Finish(Image?.IsReadOnly == true && Writing ? Hd63463Constants.WriteProtected : Hd63463Constants.DataError);
        }
    }
}
